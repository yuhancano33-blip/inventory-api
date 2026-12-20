using Inventory.Domain;

namespace Inventory.Application;

/// <summary>Persistence port. The Infrastructure layer provides the implementation.</summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Product> Items, int TotalCount)> ListAsync(
        string? search,
        bool lowStockOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StockMovement>> GetMovementsAsync(int productId, CancellationToken cancellationToken);

    void Add(Product product);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
