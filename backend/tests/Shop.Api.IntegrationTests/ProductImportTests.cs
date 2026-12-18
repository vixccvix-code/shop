using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T111: the import runs behind a job id, so these tests post a file, poll the job and then look at
/// what actually landed in the database.
/// </summary>
public sealed class ProductImportTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string Marker = "imp";

    private readonly ShopApiFactory _factory;
    private readonly string _token = $"imp{Guid.NewGuid():N}"[..12];

    public ProductImportTests(ShopApiFactory factory) => _factory = factory;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        var builder = new DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        await using var database = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
        await database.Products.Where(product => product.Sku.StartsWith(Marker)).ExecuteDeleteAsync();
    }

    private async Task<HttpClient> ClientAsync()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        return client;
    }

    private static MultipartFormDataContent Csv(string csv)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(file, "file", "import.csv");

        return content;
    }

    private static async Task<JsonElement> WaitForJobAsync(HttpClient client, Guid jobId)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var body = await (await client.GetAsync($"/api/v1/admin/products/import/{jobId}")).Content.ReadFromJsonAsync<JsonElement>();
            var status = body.GetProperty("status").GetString();

            if (status is not null && !status.Equals("queued", StringComparison.OrdinalIgnoreCase) && !status.Equals("running", StringComparison.OrdinalIgnoreCase))
            {
                return body;
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException("The import job did not finish in time.");
    }

    [Fact]
    public async Task A_csv_import_creates_a_product_and_updates_an_existing_one()
    {
        var client = await ClientAsync();
        var sku = $"{Marker}-{Guid.NewGuid():N}"[..16];

        var csv = string.Join('\n',
            "sku,name_ar,name_en,slug,price,discount_type,discount_value,stock_qty,low_stock_threshold,status",
            $"{sku},حزام جلد,Leather belt,{sku},199,percent,10,40,5,draft");

        var response = await client.PostAsync("/api/v1/admin/products/import", Csv(csv));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var accepted = await response.Content.ReadFromJsonAsync<JsonElement>();
        var job = await WaitForJobAsync(client, accepted.GetProperty("jobId").GetGuid());

        Assert.Equal(1, job.GetProperty("total").GetInt32());
        Assert.Equal(1, job.GetProperty("created").GetInt32());
        Assert.Equal(0, job.GetProperty("errors").GetArrayLength());

        var builder = new DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        await using var database = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
        var product = await database.Products.SingleAsync(row => row.Sku == sku);

        Assert.Equal(199m, product.Price);
        // 199 at 10 percent, computed by the same pricing rule as every other write path.
        Assert.Equal(179.10m, product.SalePrice);
        Assert.Equal(40, product.StockQty);

        // The same sku again updates rather than duplicating.
        var second = string.Join('\n',
            "sku,name_ar,name_en,slug,price,discount_type,discount_value,stock_qty,low_stock_threshold,status",
            $"{sku},حزام جلد,Leather belt,{sku},250,percent,10,10,5,published");

        var again = await client.PostAsync("/api/v1/admin/products/import", Csv(second));
        var job2 = await WaitForJobAsync(client, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("jobId").GetGuid());

        Assert.Equal(0, job2.GetProperty("created").GetInt32());
        Assert.Equal(1, job2.GetProperty("updated").GetInt32());

        await using var check = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
        var updated = await check.Products.SingleAsync(row => row.Sku == sku);

        Assert.Equal(250m, updated.Price);
        Assert.Equal(225.00m, updated.SalePrice);
        Assert.Equal(10, updated.StockQty);
    }

    [Fact]
    public async Task A_row_that_cannot_become_a_product_is_reported_against_its_line()
    {
        var client = await ClientAsync();

        var csv = string.Join('\n',
            "sku,name_ar,name_en,slug,price,discount_type,discount_value,stock_qty,low_stock_threshold,status",
            $"{Marker}-noslug,منتج بلا رابط,,,100,,,5,2,draft");

        var response = await client.PostAsync("/api/v1/admin/products/import", Csv(csv));
        var job = await WaitForJobAsync(client, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("jobId").GetGuid());

        Assert.Equal(0, job.GetProperty("created").GetInt32());
        var error = job.GetProperty("errors").EnumerateArray().Single();
        Assert.Equal(2, error.GetProperty("line").GetInt32());
        Assert.Contains("slug", error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task A_file_that_is_not_a_spreadsheet_is_refused()
    {
        var client = await ClientAsync();
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent("not a spreadsheet"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "notes.txt");

        var response = await client.PostAsync("/api/v1/admin/products/import", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("import.unreadable", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_unknown_job_is_a_404()
    {
        var client = await ClientAsync();

        var response = await client.GetAsync($"/api/v1/admin/products/import/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
