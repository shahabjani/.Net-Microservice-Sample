using Shared.Common.Models;
using Xunit;

namespace Shared.Common.Tests.Models;

public class ApiResponseTests
{
    [Fact]
    public void SuccessResponse_WithData_ReturnsSuccessResponse()
    {
        // Arrange
        var data = new User { Id = 1, Name = "Test", Email = "test@example.com", Role = "User" };

        // Act
        var response = ApiResponse<User>.SuccessResponse(data, "Success message");

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("Success message", response.Message);
        Assert.Equal(1, response.Data!.Id);
    }

    [Fact]
    public void ErrorResponse_WithMessage_ReturnsErrorResponse()
    {
        // Act
        var response = ApiResponse<User>.ErrorResponse("Error occurred");

        // Assert
        Assert.False(response.Success);
        Assert.Null(response.Data);
        Assert.Equal("Error occurred", response.Message);
    }

    [Fact]
    public void ErrorResponse_WithErrors_ReturnsErrorResponseWithErrors()
    {
        // Arrange
        var errors = new List<string> { "Error 1", "Error 2" };

        // Act
        var response = ApiResponse<User>.ErrorResponse("Validation failed", errors);

        // Assert
        Assert.False(response.Success);
        Assert.NotNull(response.Errors);
        Assert.Equal(2, response.Errors!.Count);
    }
}

