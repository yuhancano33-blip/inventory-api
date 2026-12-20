using Inventory.Application;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api;

[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _service;

    public ProductsController(ProductService service)
    {
        _service = service;
    }

    /// <summary>Lists active products, optionally filtered by name/SKU or by low stock.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductResponse>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool lowStock = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.ListAsync(search, lowStock, page, pageSize, cancellationToken));
    }

    /// <summary>Gets one product.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAsync(id, cancellationToken));
    }

    /// <summary>Creates a product. The SKU must be unique.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    /// <summary>Updates name, price and minimum stock.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductResponse>> Update(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>Registers incoming stock (purchase, return...).</summary>
    [HttpPost("{id:int}/stock/in")]
    public async Task<ActionResult<ProductResponse>> StockIn(int id, StockChangeRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.AddStockAsync(id, request, cancellationToken));
    }

    /// <summary>Registers outgoing stock (sale, damage...). Fails with 422 if there is not enough stock.</summary>
    [HttpPost("{id:int}/stock/out")]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProductResponse>> StockOut(int id, StockChangeRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.RemoveStockAsync(id, request, cancellationToken));
    }

    /// <summary>Stock history of a product, newest first.</summary>
    [HttpGet("{id:int}/movements")]
    public async Task<ActionResult<IReadOnlyList<MovementResponse>>> Movements(int id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetMovementsAsync(id, cancellationToken));
    }

    /// <summary>Deactivates a product (soft delete, history is kept).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await _service.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }
}
