using Inventory.Application;
using Inventory.Domain;

namespace Inventory.UnitTests;

/// <summary>In-memory repository so the application layer can be tested without a database.</summary>
public class FakeProductRepository : IProductRepository, IUnitOfWork
{
    private readonly List<Product> _products = new();
    private int _nextId = 1;

    public int SaveCount { get; private set; }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_products.FirstOrDefault(p => p.Id == id));
    }

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken)
    {
        return Task.FromResult(_products.Any(p => p.Sku == sku));
    }

    public Task<(IReadOnlyList<Product> Items, int TotalCount)> ListAsync(
        string? search,
        bool lowStockOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _products.Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (lowStockOnly)
        {
            query = query.Where(p => p.IsBelowMinimum);
        }

        var list = query.OrderBy(p => p.Name).ToList();
        IReadOnlyList<Product> items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult((items, list.Count));
    }

    public Task<IReadOnlyList<StockMovement>> GetMovementsAsync(int productId, CancellationToken cancellationToken)
    {
        var product = _products.First(p => p.Id == productId);
        IReadOnlyList<StockMovement> movements = product.Movements.Reverse().ToList();
        return Task.FromResult(movements);
    }

    public void Add(Product product)
    {
        // Simulates the identity column the database would assign.
        typeof(Product).GetProperty(nameof(Product.Id))!.SetValue(product, _nextId++);
        _products.Add(product);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
