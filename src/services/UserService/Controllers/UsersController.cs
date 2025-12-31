using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Common.Data;
using Shared.Common.Models;
using Shared.Common.Services;

namespace UserService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        ApplicationDbContext context,
        IMessageBus messageBus,
        ILogger<UsersController> logger)
    {
        _context = context;
        _messageBus = messageBus;
        _logger = logger;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<ApiResponse<List<User>>>> GetUsers()
    {
        _logger.LogInformation("Getting all users");
        var users = await _context.Users.ToListAsync();
        return Ok(ApiResponse<List<User>>.SuccessResponse(users));
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<User>>> GetUser(int id)
    {
        _logger.LogInformation("Getting user with ID: {UserId}", id);
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            return NotFound(ApiResponse<User>.ErrorResponse("User not found"));
        }

        return Ok(ApiResponse<User>.SuccessResponse(user));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<User>>> CreateUser(User user)
    {
        _logger.LogInformation("Creating new user: {Email}", user.Email);
        
        if (await _context.Users.AnyAsync(u => u.Email == user.Email))
        {
            _logger.LogWarning("User with email {Email} already exists", user.Email);
            return BadRequest(ApiResponse<User>.ErrorResponse("User with this email already exists"));
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Publish event asynchronously
        var correlationId = HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();
        var userCreatedEvent = new UserCreatedEvent
        {
            UserId = user.Id,
            Email = user.Email,
            Name = user.Name
        };
        
        await _messageBus.PublishAsync("user.created", userCreatedEvent, correlationId);
        _logger.LogInformation("Published user.created event for user {UserId}", user.Id);

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, 
            ApiResponse<User>.SuccessResponse(user));
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<User>>> UpdateUser(int id, User user)
    {
        _logger.LogInformation("Updating user with ID: {UserId}", id);
        
        if (id != user.Id)
        {
            return BadRequest(ApiResponse<User>.ErrorResponse("User ID mismatch"));
        }

        _context.Entry(user).State = EntityState.Modified;
        
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Users.AnyAsync(e => e.Id == id))
            {
                return NotFound(ApiResponse<User>.ErrorResponse("User not found"));
            }
            throw;
        }

        return Ok(ApiResponse<User>.SuccessResponse(user));
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteUser(int id)
    {
        _logger.LogInformation("Deleting user with ID: {UserId}", id);
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("User not found"));
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(null, "User deleted successfully"));
    }
}

