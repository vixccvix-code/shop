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
        .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
        .WithHeaders("content-type", "authorization", "x-revalidate-secret")
        // The apps' fetch calls read these; without them a browser hides the values.
        .WithExposedHeaders("retry-after")
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10)));
});

// 11 §5.3: settings:public lives in IMemoryCache.
builder.Services.AddMemoryCache();

// 08 line 58: POST /orders is rate limited, because it is the one anonymous write that costs money.
builder.Services.AddRateLimiter(options =>
{
    // Without this the limiter answers 503, which reads as "the shop is down" rather than "slow down" — and
    // a test asserting 429 is how that difference was found.
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { code = "rate_limited", title = "Too many requests." },
            cancellationToken);
    };

    options.AddFixedWindowLimiter("orders", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        // Configurable so a test can prove the stock race without the limiter deciding the outcome first.
        limiter.PermitLimit = builder.Configuration.GetValue("Orders:RateLimit:PermitLimit", 10);
    });

    // Sign-in is the endpoint a password guesser uses, so it gets the tightest window of the three. It is
    // partitioned by address and by the email being tried: a whole office behind one address must not be
    // locked out because one of its people mistyped a password, and one address must not be able to hammer a
    // thousand accounts.
    options.AddPolicy("auth", context =>
    {
        var email = "anonymous";

        try
        {
            if (context.Request.HasJsonContentType())
            {
                context.Request.EnableBuffering();
                using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
                var body = reader.ReadToEndAsync().GetAwaiter().GetResult();
                context.Request.Body.Position = 0;

                using var document = System.Text.Json.JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);

                if (document.RootElement.TryGetProperty("email", out var value))
                {
                    email = value.GetString()?.ToLowerInvariant() ?? "anonymous";
                }
            }
        }
        catch (Exception)
        {
            // A body that cannot be read is still limited; it just shares the anonymous partition.
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            $"{context.Connection.RemoteIpAddress}|{email}",
            _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                PermitLimit = builder.Configuration.GetValue("Auth:RateLimit:PermitLimit", 10)
            });
    });

    // The contact form is anonymous and writes a row, so it is limited like the order endpoint.
    options.AddFixedWindowLimiter("contact", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.PermitLimit = builder.Configuration.GetValue("Contact:RateLimit:PermitLimit", 3);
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
app.UseMiddleware<Shop.Api.Middleware.SecurityHeadersMiddleware>();
app.UseCors();
app.UseRateLimiter();
app.UseAuthorization();
// Uploaded images are served from wwwroot (06 §3 allows wwwroot as the storage target).
app.UseStaticFiles();

app.MapControllers();
// T604: three answers, because a monitor needs to tell "the process is alive" from "it can serve".
//   /health/live   — the process answers at all; a restart is the right response to a failure here.
//   /health/ready  — the database and the storage answer; a load balancer should take this node out.
//   /health        — the same checks, for anything that only knows one path.
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    // Liveness must not depend on the database: a database outage is not a reason to restart a healthy process.
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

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
