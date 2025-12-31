using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Common.Data;
using Shared.Common.Models;
using Shared.Common.Services;

namespace ProductService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(
        ApplicationDbContext context,
        IMessageBus messageBus,
        ILogger<ProductsController> logger)
    {
        _context = context;
        _messageBus = messageBus;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<Product>>>> GetProducts()
    {
        _logger.LogInformation("Getting all products");
        var products = await _context.Products.ToListAsync();
        return Ok(ApiResponse<List<Product>>.SuccessResponse(products));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<Product>>> GetProduct(int id)
    {
        _logger.LogInformation("Getting product with ID: {ProductId}", id);
        var product = await _context.Products.FindAsync(id);
        
        if (product == null)
        {
            _logger.LogWarning("Product with ID {ProductId} not found", id);
            return NotFound(ApiResponse<Product>.ErrorResponse("Product not found"));
        }

        return Ok(ApiResponse<Product>.SuccessResponse(product));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<Product>>> CreateProduct(Product product)
    {
        _logger.LogInformation("Creating new product: {ProductName}", product.Name);
        
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Publish event
        var correlationId = HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();
        var productUpdatedEvent = new ProductUpdatedEvent
        {
            ProductId = product.Id,
            Name = product.Name,
            Price = product.Price,
            Stock = product.Stock
        };
        
        await _messageBus.PublishAsync("product.created", productUpdatedEvent, correlationId);
        _logger.LogInformation("Published product.created event for product {ProductId}", product.Id);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, 
            ApiResponse<Product>.SuccessResponse(product));
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<Product>>> UpdateProduct(int id, Product product)
    {
        _logger.LogInformation("Updating product with ID: {ProductId}", id);
        
        if (id != product.Id)
        {
            return BadRequest(ApiResponse<Product>.ErrorResponse("Product ID mismatch"));
        }

        _context.Entry(product).State = EntityState.Modified;
        
        try
        {
            await _context.SaveChangesAsync();
            
            // Publish update event
            var correlationId = HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();
            var productUpdatedEvent = new ProductUpdatedEvent
            {
                ProductId = product.Id,
                Name = product.Name,
                Price = product.Price,
                Stock = product.Stock
            };
            
            await _messageBus.PublishAsync("product.updated", productUpdatedEvent, correlationId);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Products.AnyAsync(e => e.Id == id))
            {
                return NotFound(ApiResponse<Product>.ErrorResponse("Product not found"));
            }
            throw;
        }

        return Ok(ApiResponse<Product>.SuccessResponse(product));
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteProduct(int id)
    {
        _logger.LogInformation("Deleting product with ID: {ProductId}", id);
        var product = await _context.Products.FindAsync(id);
        
        if (product == null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Product not found"));
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(null, "Product deleted successfully"));
    }
}

