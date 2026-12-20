using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Application;
using Inventory.Domain;

namespace Inventory.IntegrationTests;

public class ProductsApiTests : IClassFixture<InventoryApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client;

    public ProductsApiTests(InventoryApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static string NewSku() => $"T-{Guid.NewGuid():N}"[..12];

    private async Task<ProductResponse> CreateAsync(string sku, int initialStock = 0, int minimumStock = 2, string name = "Test product")
    {
        var response = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(sku, name, 15_000m, minimumStock, initialStock));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductResponse>(Json))!;
    }

    [Fact]
    public async Task Create_ThenGetById_ReturnsProduct()
    {
        var sku = NewSku();
        var created = await CreateAsync(sku, initialStock: 7);

        var fetched = await _client.GetFromJsonAsync<ProductResponse>($"/api/products/{created.Id}", Json);

        Assert.Equal(sku.ToUpperInvariant(), fetched!.Sku);
        Assert.Equal(7, fetched.Stock);
    }

    [Fact]
    public async Task Create_DuplicateSku_ReturnsConflict()
    {
        var sku = NewSku();
        await CreateAsync(sku);

        var response = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(sku.ToLowerInvariant(), "Duplicate", 10m, 0, 0));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidPayload_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { sku = "", name = "", price = -5 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StockInAndOut_UpdatesStock_AndHistory()
    {
        var product = await CreateAsync(NewSku());

        await _client.PostAsJsonAsync($"/api/products/{product.Id}/stock/in", new StockChangeRequest(20, "Purchase"));
        var outResponse = await _client.PostAsJsonAsync($"/api/products/{product.Id}/stock/out", new StockChangeRequest(5, "Sale"));
        var updated = await outResponse.Content.ReadFromJsonAsync<ProductResponse>(Json);
        var history = await _client.GetFromJsonAsync<List<MovementResponse>>($"/api/products/{product.Id}/movements", Json);

        Assert.Equal(HttpStatusCode.OK, outResponse.StatusCode);
        Assert.Equal(15, updated!.Stock);
        Assert.Equal(2, history!.Count);
        Assert.Equal(MovementType.Out, history[0].Type);
    }

    [Fact]
    public async Task StockOut_MoreThanAvailable_ReturnsUnprocessableEntity()
    {
        var product = await CreateAsync(NewSku(), initialStock: 1);

        var response = await _client.PostAsJsonAsync($"/api/products/{product.Id}/stock/out", new StockChangeRequest(10, "Sale"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task List_LowStockFilter_ReturnsOnlyProductsBelowMinimum()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        await CreateAsync(NewSku(), initialStock: 0, minimumStock: 5, name: $"Low {marker}");
        await CreateAsync(NewSku(), initialStock: 50, minimumStock: 5, name: $"Full {marker}");

        var result = await _client.GetFromJsonAsync<PagedResult<ProductResponse>>($"/api/products?search={marker}&lowStock=true", Json);

        Assert.Equal(1, result!.TotalCount);
        Assert.StartsWith("Low", result.Items[0].Name);
    }

    [Fact]
    public async Task Deactivate_RemovesProductFromList()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var product = await CreateAsync(NewSku(), name: $"Old {marker}");

        var delete = await _client.DeleteAsync($"/api/products/{product.Id}");
        var result = await _client.GetFromJsonAsync<PagedResult<ProductResponse>>($"/api/products?search={marker}", Json);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(0, result!.TotalCount);
    }

    [Fact]
    public async Task GetById_Unknown_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/products/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReportsHealthy()
    {
        var response = await _client.GetStringAsync("/health");

        Assert.Equal("Healthy", response);
    }
}
