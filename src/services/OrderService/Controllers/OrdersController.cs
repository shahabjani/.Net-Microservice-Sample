using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Common.Data;
using Shared.Common.Models;
using Shared.Common.Services;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        ApplicationDbContext context,
        IMessageBus messageBus,
        ILogger<OrdersController> logger)
    {
        _context = context;
        _messageBus = messageBus;
        _logger = logger;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<ApiResponse<List<Order>>>> GetOrders()
    {
        _logger.LogInformation("Getting all orders");
        var orders = await _context.Orders
            .Include(o => o.Items)
            .ToListAsync();
        return Ok(ApiResponse<List<Order>>.SuccessResponse(orders));
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<Order>>> GetOrder(int id)
    {
        _logger.LogInformation("Getting order with ID: {OrderId}", id);
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        
        if (order == null)
        {
            _logger.LogWarning("Order with ID {OrderId} not found", id);
            return NotFound(ApiResponse<Order>.ErrorResponse("Order not found"));
        }

        return Ok(ApiResponse<Order>.SuccessResponse(order));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<Order>>> CreateOrder(Order order)
    {
        _logger.LogInformation("Creating new order for user: {UserId}", order.UserId);
        
        order.CreatedAt = DateTime.UtcNow;
        order.Status = "Pending";
        order.TotalAmount = order.Items.Sum(i => i.Price * i.Quantity);
        
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Publish event
        var correlationId = HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();
        var orderCreatedEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            UserId = order.UserId,
            TotalAmount = order.TotalAmount
        };
        
        await _messageBus.PublishAsync("order.created", orderCreatedEvent, correlationId);
        _logger.LogInformation("Published order.created event for order {OrderId}", order.Id);

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, 
            ApiResponse<Order>.SuccessResponse(order));
    }

    [HttpPut("{id}/status")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<Order>>> UpdateOrderStatus(int id, [FromBody] string status)
    {
        _logger.LogInformation("Updating order {OrderId} status to {Status}", id, status);
        
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
        {
            return NotFound(ApiResponse<Order>.ErrorResponse("Order not found"));
        }

        order.Status = status;
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<Order>.SuccessResponse(order));
    }
}

