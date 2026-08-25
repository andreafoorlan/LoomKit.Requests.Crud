using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseHandlerTests
{
    [Fact]
    public async Task HandleAsync_AuthorizeFails_ReturnsErrorAndSkipsValidateAndProcess()
    {
        var handler = new TestBaseHandler { AuthorizeShouldFail = true };

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.False(handler.ValidateCalled);
        Assert.False(handler.ProcessCalled);
    }

    [Fact]
    public async Task HandleAsync_ValidateFails_ReturnsErrorAndSkipsProcess()
    {
        var handler = new TestBaseHandler { ValidateShouldFail = true };

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.False(handler.ProcessCalled);
    }

    [Fact]
    public async Task HandleAsync_ProcessFails_ReturnsThatFailure()
    {
        var handler = new TestBaseHandler { ProcessShouldFail = true };

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task HandleAsync_ProcessReturnsNullValue_ReturnsGenericError()
    {
        // Regression: the old code discarded this error and fell through to a null-reference `.ToEsit()`.
        var handler = new TestBaseHandler { ProcessReturnsNull = true };

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Generic, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ProcessThrows_ReturnsUnexpectedErrorFromHandleException()
    {
        var handler = new TestBaseHandler { ProcessShouldThrow = true };

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Unexpected, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_ReturnsSuccessResponse()
    {
        var handler = new TestBaseHandler();

        var result = await handler.HandleAsync(new SimpleRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Value!.Value);
    }
}
