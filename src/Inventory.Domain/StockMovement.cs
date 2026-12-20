namespace Inventory.Domain;

public enum MovementType
{
    In,
    Out
}

/// <summary>An entry in a product's stock history. Created only by <see cref="Product"/>.</summary>
public class StockMovement
{
    // Required by EF Core.
    private StockMovement()
    {
    }

    internal StockMovement(MovementType type, int quantity, string? reason)
    {
        Type = type;
        Quantity = quantity;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public MovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
