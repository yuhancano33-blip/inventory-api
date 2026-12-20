using Inventory.Domain;

namespace Inventory.Application;

/// <summary>
/// Application use cases for products. Coordinates the domain model and persistence,
/// without knowing anything about HTTP or the database engine.
/// </summary>
public class ProductService
{
    public const int MaxPageSize = 50;

    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IProductRepository products, IUnitOfWork unitOfWork)
    {
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var sku = Product.NormalizeSku(request.Sku);
        if (await _products.SkuExistsAsync(sku, cancellationToken))
        {
            throw new ConflictException($"A product with SKU {sku} already exists.");
        }

        var product = new Product(sku, request.Name, request.Price, request.MinimumStock);
        if (request.InitialStock > 0)
        {
            product.AddStock(request.InitialStock, "Initial stock");
        }

        _products.Add(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await FindAsync(id, cancellationToken);
        return product.ToResponse();
    }

    public async Task<PagedResult<ProductResponse>> ListAsync(
        string? search,
        bool lowStockOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await _products.ListAsync(search, lowStockOnly, page, pageSize, cancellationToken);
        return new PagedResult<ProductResponse>(items.Select(p => p.ToResponse()).ToList(), page, pageSize, total);
    }

    public async Task<ProductResponse> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await FindAsync(id, cancellationToken);
        product.UpdateDetails(request.Name, request.Price, request.MinimumStock);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> AddStockAsync(int id, StockChangeRequest request, CancellationToken cancellationToken = default)
    {
        var product = await FindAsync(id, cancellationToken);
        product.AddStock(request.Quantity, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> RemoveStockAsync(int id, StockChangeRequest request, CancellationToken cancellationToken = default)
    {
        var product = await FindAsync(id, cancellationToken);
        product.RemoveStock(request.Quantity, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await FindAsync(id, cancellationToken);
        product.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MovementResponse>> GetMovementsAsync(int id, CancellationToken cancellationToken = default)
    {
        await FindAsync(id, cancellationToken);
        var movements = await _products.GetMovementsAsync(id, cancellationToken);
        return movements.Select(m => m.ToResponse()).ToList();
    }

    private async Task<Product> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product {id} was not found.");
    }
}
