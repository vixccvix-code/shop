using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Text;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi.Models;
using Serilog;
using Shop.Api.Authorization;
using Shop.Api.Health;
using Shop.Api.Middleware;
using Shop.Application;
using Shop.Application.Common.Interfaces;
using Shop.Infrastructure;
using Shop.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

// Serilog from configuration (appsettings.json:Serilog), console sink by default.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Errors: RFC 7807 problem+json everywhere (specs/08-api-contract.md).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// T004b: every route lives under /api/v1 (BR-5). The version comes from the URL segment and is
// never assumed, so a request without /v1 cannot match a versioned route.
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
    options.AssumeDefaultVersionWhenUnspecified = false;
    options.ReportApiVersions = true;
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// 08 writes enums as lowercase strings ("status":"published", "type":"percent"), and 07's Postgres
// enums are lowercase too, so the wire format is camelCase strings rather than numbers.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)));

// Swagger is the source of truth for the API contract (01 §2), served at /swagger/v1/swagger.json.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Shop API",
        Version = "v1",
        Description = "Arabic-first storefront + admin API. All paths live under /api/v1 (T004b adds versioning)."
    });

    // One Swagger document per API version, matched by the ApiExplorer group name.
    options.DocInclusionPredicate((documentName, apiDescription) =>
        string.Equals(apiDescription.GroupName, documentName, StringComparison.OrdinalIgnoreCase));

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT access token (15 minutes) from /api/v1/auth/login."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// Health checks: /health (06 §5). The database check is registered only when a connection
// string is configured, so a fresh clone without a database still starts and answers /health.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);

if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Default")))
{
    builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("db", tags: ["ready"]);
}

builder.Services.AddHealthChecks().AddCheck<StorageHealthCheck>("storage", tags: ["ready"]);

// The storefront calls a few endpoints straight from the browser — cart validation, the coupon check,
// the order POST and the search suggestions — so the API has to allow the apps' origins.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(
            builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:3000", "http://localhost:3001"])
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// 11 §5.3: settings:public lives in IMemoryCache.
builder.Services.AddMemoryCache();

// 08 line 58: POST /orders is rate limited, because it is the one anonymous write that costs money.
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("orders", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        // Configurable so a test can prove the stock race without the limiter deciding the outcome first.
        limiter.PermitLimit = builder.Configuration.GetValue("Orders:RateLimit:PermitLimit", 10);
    });
});
builder.Services.AddApplication();
builder.Services.AddHostedService<Shop.Api.Import.ProductImportWorker>();

// T306: banners and sections come and go on their dates.
builder.Services.AddHostedService<Shop.Api.Services.ContentScheduleWorker>();

// T115: the storefront is told to revalidate the settings tag after a save (11 §5.3).
builder.Services.AddHttpClient(nameof(Shop.Api.Services.StorefrontRevalidator));
builder.Services.AddSingleton<Shop.Application.Common.Interfaces.IStorefrontRevalidator, Shop.Api.Services.StorefrontRevalidator>();

// T408: the optional new-order notification. The log-only implementation is the default; a real provider
// replaces this registration and nothing else.
builder.Services.AddScoped<Shop.Application.Common.Interfaces.INewOrderNotifier, Shop.Api.Services.LoggingNewOrderNotifier>();
builder.Services.AddScoped<Shop.Application.Common.Interfaces.IAccountNotifier, Shop.Api.Services.LoggingAccountNotifier>();
builder.Services.AddInfrastructure(builder.Configuration);

// T005: JWT bearer authentication (01 §2: access token 15 minutes) and one policy per permission.
// The options are resolved from configuration when the host starts, not read eagerly here.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;

        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    // 08's /me routes: any signed-in account, staff or customer.
    options.AddPolicy("customer", policy => policy.RequireAuthenticatedUser());

    foreach (var permission in SeedData.AdminPermissions.Union(SeedData.StaffPermissions, StringComparer.Ordinal))
    {
        options.AddPolicy(permission, policy => policy
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permission)));
    }
});

builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, Shop.Api.Identity.HttpCurrentUser>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseMiddleware<Shop.Api.Middleware.AuditLogMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Shop API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseCors();
app.UseRateLimiter();
app.UseAuthorization();
// Uploaded images are served from wwwroot (06 §3 allows wwwroot as the storage target).
app.UseStaticFiles();

app.MapControllers();
app.MapHealthChecks("/health");

// Seed the first admin from configuration when enabled (dev/staging only).
if (app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
    await AdminSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, logger);
}

// SAMPLE DATA: a small presentable catalog so a fresh clone looks like a shop rather than an empty
// admin. It only runs when the catalog is empty, and every row carries the SAMPLE- SKU prefix.
using (var seedScope = app.Services.CreateScope())
{
    await seedScope.ServiceProvider
        .GetRequiredService<Shop.Infrastructure.Persistence.SampleCatalogSeeder>()
        .SeedAsync(CancellationToken.None);
}

app.Run();

// Needed by WebApplicationFactory in Shop.Api.IntegrationTests.
public partial class Program;
