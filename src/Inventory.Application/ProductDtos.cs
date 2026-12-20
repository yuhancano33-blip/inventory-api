using System.ComponentModel.DataAnnotations;
using Inventory.Domain;

namespace Inventory.Application;

public record CreateProductRequest(
    [Required, MaxLength(40)] string Sku,
    [Required, MaxLength(200)] string Name,
    [Range(0.01, 1_000_000_000)] decimal Price,
    [Range(0, 1_000_000)] int MinimumStock,
    [Range(0, 1_000_000)] int InitialStock);

public record UpdateProductRequest(
    [Required, MaxLength(200)] string Name,
    [Range(0.01, 1_000_000_000)] decimal Price,
    [Range(0, 1_000_000)] int MinimumStock);

public record StockChangeRequest(
    [Range(1, 1_000_000)] int Quantity,
    [MaxLength(300)] string? Reason);

public record ProductResponse(
    int Id,
    string Sku,
    string Name,
    decimal Price,
    int Stock,
    int MinimumStock,
    bool IsBelowMinimum,
    bool IsActive);

public record MovementResponse(int Id, MovementType Type, int Quantity, string? Reason, DateTime CreatedAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public static class ProductMappings
{
    public static ProductResponse ToResponse(this Product product) => new(
        product.Id,
        product.Sku,
        product.Name,
        product.Price,
        product.Stock,
        product.MinimumStock,
        product.IsBelowMinimum,
        product.IsActive);

    public static MovementResponse ToResponse(this StockMovement movement) => new(
        movement.Id,
        movement.Type,
        movement.Quantity,
        movement.Reason,
        movement.CreatedAt);
}
