using Inventory.Domain;

namespace Inventory.UnitTests;

public class ProductTests
{
    private static Product NewProduct(int minimumStock = 5) => new("  kb-001 ", "Mechanical keyboard", 250_000m, minimumStock);

    [Fact]
    public void Constructor_NormalizesSku_AndStartsActiveWithNoStock()
    {
        var product = NewProduct();

        Assert.Equal("KB-001", product.Sku);
        Assert.True(product.IsActive);
        Assert.Equal(0, product.Stock);
    }

    [Theory]
    [InlineData("", "Name", 10, 0)]
    [InlineData("SKU", " ", 10, 0)]
    [InlineData("SKU", "Name", 0, 0)]
    [InlineData("SKU", "Name", 10, -1)]
    public void Constructor_RejectsInvalidData(string sku, string name, double price, int minimumStock)
    {
        Assert.Throws<DomainException>(() => new Product(sku, name, (decimal)price, minimumStock));
    }

    [Fact]
    public void AddStock_IncreasesStock_AndRecordsMovement()
    {
        var product = NewProduct();

        var movement = product.AddStock(10, "Purchase order 15");

        Assert.Equal(10, product.Stock);
        Assert.Equal(MovementType.In, movement.Type);
        Assert.Single(product.Movements);
    }

    [Fact]
    public void RemoveStock_DecreasesStock()
    {
        var product = NewProduct();
        product.AddStock(10, null);

        product.RemoveStock(4, "Sale");

        Assert.Equal(6, product.Stock);
        Assert.Equal(2, product.Movements.Count);
    }

    [Fact]
    public void RemoveStock_MoreThanAvailable_Throws_AndKeepsStock()
    {
        var product = NewProduct();
        product.AddStock(3, null);

        Assert.Throws<DomainException>(() => product.RemoveStock(5, "Sale"));
        Assert.Equal(3, product.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void StockChanges_RequirePositiveQuantity(int quantity)
    {
        var product = NewProduct();

        Assert.Throws<DomainException>(() => product.AddStock(quantity, null));
    }

    [Fact]
    public void IsBelowMinimum_DependsOnStock()
    {
        var product = NewProduct(minimumStock: 5);
        Assert.True(product.IsBelowMinimum);

        product.AddStock(5, null);
        Assert.False(product.IsBelowMinimum);
    }

    [Fact]
    public void InactiveProduct_CannotChangeStock()
    {
        var product = NewProduct();
        product.Deactivate();

        Assert.Throws<DomainException>(() => product.AddStock(1, null));
    }
}
