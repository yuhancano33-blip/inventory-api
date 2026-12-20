using Inventory.Application;
using Inventory.Domain;

namespace Inventory.UnitTests;

public class ProductServiceTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(_repository, _repository);
    }

    [Fact]
    public async Task Create_WithInitialStock_RecordsMovement_AndSaves()
    {
        var product = await _service.CreateAsync(new CreateProductRequest("mouse-01", "Wireless mouse", 80_000m, 2, 10));

        var movements = await _service.GetMovementsAsync(product.Id);

        Assert.Equal("MOUSE-01", product.Sku);
        Assert.Equal(10, product.Stock);
        Assert.Single(movements);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task Create_WithExistingSku_ThrowsConflict()
    {
        await _service.CreateAsync(new CreateProductRequest("MON-27", "Monitor 27", 900_000m, 1, 0));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new CreateProductRequest("mon-27", "Another monitor", 800_000m, 1, 0)));
    }

    [Fact]
    public async Task Get_UnknownProduct_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(999));
    }

    [Fact]
    public async Task RemoveStock_WithoutEnoughStock_ThrowsDomainException()
    {
        var product = await _service.CreateAsync(new CreateProductRequest("CAB-01", "USB-C cable", 20_000m, 5, 2));

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.RemoveStockAsync(product.Id, new StockChangeRequest(3, "Sale")));
    }

    [Fact]
    public async Task List_LowStockOnly_ReturnsProductsBelowMinimum()
    {
        await _service.CreateAsync(new CreateProductRequest("A-1", "Alpha", 10m, 5, 1));
        await _service.CreateAsync(new CreateProductRequest("B-1", "Beta", 10m, 5, 50));

        var result = await _service.ListAsync(null, lowStockOnly: true, page: 1, pageSize: 10);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("A-1", result.Items[0].Sku);
    }

    [Fact]
    public async Task List_ClampsPageSize()
    {
        var result = await _service.ListAsync(null, false, page: 0, pageSize: 500);

        Assert.Equal(1, result.Page);
        Assert.Equal(ProductService.MaxPageSize, result.PageSize);
    }

    [Fact]
    public async Task Deactivate_HidesProductFromList()
    {
        var product = await _service.CreateAsync(new CreateProductRequest("OLD-1", "Old item", 10m, 0, 0));

        await _service.DeactivateAsync(product.Id);
        var result = await _service.ListAsync(null, false, 1, 10);

        Assert.Equal(0, result.TotalCount);
    }
}
