using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Shared.Common.Data;
using Shared.Common.Models;
using Shared.Common.Services;
using UserService.Controllers;
using Xunit;

namespace UserService.Tests.Controllers;

public class UsersControllerTests
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<IMessageBus> _messageBusMock;
    private readonly Mock<ILogger<UsersController>> _loggerMock;
    private readonly UsersController _controller;

    public UsersControllerTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _messageBusMock = new Mock<IMessageBus>();
        _loggerMock = new Mock<ILogger<UsersController>>();
        _controller = new UsersController(_context, _messageBusMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetUsers_ReturnsOkResult()
    {
        // Arrange
        _context.Users.Add(new User { Id = 1, Name = "Test User", Email = "test@example.com", Role = "User" });
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetUsers();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<List<User>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Single(response.Data!);
    }

    [Fact]
    public async Task GetUser_WithValidId_ReturnsUser()
    {
        // Arrange
        var user = new User { Id = 1, Name = "Test User", Email = "test@example.com", Role = "User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetUser(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<User>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Test User", response.Data!.Name);
    }

    [Fact]
    public async Task GetUser_WithInvalidId_ReturnsNotFound()
    {
        // Act
        var result = await _controller.GetUser(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateUser_WithValidData_ReturnsCreated()
    {
        // Arrange
        var newUser = new User { Name = "New User", Email = "new@example.com", Role = "User" };

        // Act
        var result = await _controller.CreateUser(newUser);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<User>>(createdResult.Value);
        Assert.True(response.Success);
        Assert.Equal("New User", response.Data!.Name);
        _messageBusMock.Verify(m => m.PublishAsync(It.IsAny<string>(), It.IsAny<UserCreatedEvent>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmail_ReturnsBadRequest()
    {
        // Arrange
        _context.Users.Add(new User { Id = 1, Name = "Existing User", Email = "existing@example.com", Role = "User" });
        await _context.SaveChangesAsync();

        var newUser = new User { Name = "New User", Email = "existing@example.com", Role = "User" };

        // Act
        var result = await _controller.CreateUser(newUser);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }
}

