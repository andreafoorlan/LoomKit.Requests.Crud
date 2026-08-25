using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseHandlerWithDtoTests
{
    private static SimpleWithDtoRequest Request() => new() { Data = new SimpleDto { Text = "hello" } };

    [Fact]
    public async Task HandleAsync_AuthorizeFails_ReturnsError()
    {
        var handler = new TestHandlerWithDto { AuthorizeShouldFail = true };

        var result = await handler.HandleAsync(Request(), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task HandleAsync_ValidateFails_ReturnsError()
    {
        var handler = new TestHandlerWithDto { ValidateShouldFail = true };

        var result = await handler.HandleAsync(Request(), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task HandleAsync_ProcessReturnsNullValue_ReturnsGenericError()
    {
        var handler = new TestHandlerWithDto { ProcessReturnsNull = true };

        var result = await handler.HandleAsync(Request(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Generic, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ProcessThrows_ReturnsUnexpectedError()
    {
        var handler = new TestHandlerWithDto { ProcessShouldThrow = true };

        var result = await handler.HandleAsync(Request(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Unexpected, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_ReturnsDataFromRequest()
    {
        var handler = new TestHandlerWithDto();
        var request = Request();

        var result = await handler.HandleAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("hello", result.Value!.Data!.Text);
    }
}
