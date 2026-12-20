namespace Inventory.Domain;

/// <summary>
/// A product in the inventory. All stock changes go through this class,
/// so business rules (no negative stock, valid prices) live in one place.
/// </summary>
public class Product
{
    private readonly List<StockMovement> _movements = new();

    // Required by EF Core.
    private Product()
    {
    }

    public Product(string sku, string name, decimal price, int minimumStock)
    {
        Sku = NormalizeSku(sku);
        SetDetails(name, price, minimumStock);
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public int MinimumStock { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<StockMovement> Movements => _movements.AsReadOnly();

    public bool IsBelowMinimum => Stock < MinimumStock;

    public void UpdateDetails(string name, decimal price, int minimumStock)
    {
        EnsureActive();
        SetDetails(name, price, minimumStock);
    }

    public StockMovement AddStock(int quantity, string? reason)
    {
        EnsureActive();
        EnsurePositive(quantity);

        Stock += quantity;
        return Record(MovementType.In, quantity, reason);
    }

    public StockMovement RemoveStock(int quantity, string? reason)
    {
        EnsureActive();
        EnsurePositive(quantity);

        if (quantity > Stock)
        {
            throw new DomainException($"Not enough stock for {Sku}. Available: {Stock}, requested: {quantity}.");
        }

        Stock -= quantity;
        return Record(MovementType.Out, quantity, reason);
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public static string NormalizeSku(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainException("SKU is required.");
        }

        return sku.Trim().ToUpperInvariant();
    }

    private void SetDetails(string name, decimal price, int minimumStock)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Name is required.");
        }

        if (price <= 0)
        {
            throw new DomainException("Price must be greater than zero.");
        }

        if (minimumStock < 0)
        {
            throw new DomainException("Minimum stock cannot be negative.");
        }

        Name = name.Trim();
        Price = price;
        MinimumStock = minimumStock;
    }

    private StockMovement Record(MovementType type, int quantity, string? reason)
    {
        var movement = new StockMovement(type, quantity, reason);
        _movements.Add(movement);
        return movement;
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new DomainException($"Product {Sku} is inactive.");
        }
    }

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Quantity must be greater than zero.");
        }
    }
}
