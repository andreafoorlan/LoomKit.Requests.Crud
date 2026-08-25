using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseCreateHandlerTests
{
    private static (TestCreateHandler Handler, FakeBaseRepository Repository, FakeUnitOfWork UnitOfWork) Build()
    {
        var repository = new FakeBaseRepository();
        var unitOfWork = new FakeUnitOfWork();
        return (new TestCreateHandler(repository, unitOfWork), repository, unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_AuthorizeFails_RepositoryNeverCalled()
    {
        var (handler, repository, _) = Build();
        handler.AuthorizeShouldFail = true;

        var result = await handler.HandleAsync(new TestCreateRequest { Data = new CreateRequestDto { Name = "a" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, repository.CreateAsyncCallCount);
    }

    [Fact]
    public async Task HandleAsync_ValidateBusinessRulesFails_RepositoryNeverCalled()
    {
        var (handler, repository, _) = Build();
        handler.ValidateBusinessRulesShouldFail = true;

        var result = await handler.HandleAsync(new TestCreateRequest { Data = new CreateRequestDto { Name = "a" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, repository.CreateAsyncCallCount);
    }

    [Fact]
    public async Task HandleAsync_CreateEntityFails_ReturnsThatError()
    {
        var (handler, _, _) = Build();
        handler.CreateEntityShouldFail = true;

        var result = await handler.HandleAsync(new TestCreateRequest { Data = new CreateRequestDto { Name = "a" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_CallsCreateSaveMapAndCommitWithNote()
    {
        var (handler, repository, unitOfWork) = Build();
        var request = new TestCreateRequest { Data = new CreateRequestDto { Name = "widget" }, Note = "created via test" };

        var result = await handler.HandleAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.CreateAsyncCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
        Assert.Equal(1, unitOfWork.CommitCallCount);
        Assert.Equal(2, handler.MapToDtoCalledWith.Count); // pre-commit + post-commit re-map
        Assert.All(handler.MapToDtoCalledWith, e => Assert.Equal(repository.LastCreated, e));

        var audit = new TestAudit();
        var stamped = unitOfWork.LastAuditBuilder!(audit, new LoomKit.Requests.Crud.Models.Change());
        Assert.Equal("created via test", stamped!.Note);

        Assert.Equal("widget", result.Value!.Data!.Name);
    }

    [Fact]
    public async Task HandleAsync_ExceptionDuringCreate_RollsBackBeforeHandlingException()
    {
        var (handler, _, unitOfWork) = Build();
        handler.ThrowOnCreate = true;

        var result = await handler.HandleAsync(new TestCreateRequest { Data = new CreateRequestDto { Name = "a" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Unexpected, result.Error!.Code);
        Assert.Equal(1, unitOfWork.RollbackCallCount);
    }

    [Fact]
    public async Task HandleAsync_BuildResponseReturnsNull_ReturnsGenericError()
    {
        var (handler, _, _) = Build();
        handler.ResponseIsNull = true;

        var result = await handler.HandleAsync(new TestCreateRequest { Data = new CreateRequestDto { Name = "a" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.Generic, result.Error!.Code);
    }
}
