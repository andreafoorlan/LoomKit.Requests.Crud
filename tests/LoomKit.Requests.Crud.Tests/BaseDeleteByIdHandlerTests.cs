using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseDeleteByIdHandlerTests
{
    private static (TestDeleteByIdHandler Handler, FakeBaseRepository Repository, FakeUnitOfWork UnitOfWork) Build()
    {
        var repository = new FakeBaseRepository();
        repository.Entities.Add(new TestEntity { Id = 1, Name = "existing" });
        var unitOfWork = new FakeUnitOfWork();
        return (new TestDeleteByIdHandler(repository, unitOfWork), repository, unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_EntityNotFound_ReturnsNotFoundAndSkipsDelete()
    {
        var (handler, repository, _) = Build();

        var result = await handler.HandleAsync(new TestDeleteByIdRequest { Data = new DeleteRequestDto { Id = 999 } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.NotFound, result.Error!.Code);
        Assert.Equal(0, repository.DeleteAsyncCallCount);
    }

    [Fact]
    public async Task HandleAsync_ValidateBusinessRulesFails_DeleteNeverCalled()
    {
        var (handler, repository, _) = Build();
        handler.ValidateBusinessRulesShouldFail = true;

        var result = await handler.HandleAsync(new TestDeleteByIdRequest { Data = new DeleteRequestDto { Id = 1 } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, repository.DeleteAsyncCallCount);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_DeletesMapsAndCommitsWithNote()
    {
        var (handler, repository, unitOfWork) = Build();

        var result = await handler.HandleAsync(new TestDeleteByIdRequest { Data = new DeleteRequestDto { Id = 1 }, Note = "cleanup" }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.DeleteAsyncCallCount);
        Assert.Equal(1, unitOfWork.CommitCallCount);
        Assert.Equal(2, handler.MapToDtoCalledWith.Count);

        var audit = new TestAudit();
        var stamped = unitOfWork.LastAuditBuilder!(audit, new LoomKit.Requests.Crud.Models.Change());
        Assert.Equal("cleanup", stamped!.Note);
    }

    [Fact]
    public async Task HandleAsync_ExceptionDuringBusinessRules_RollsBack()
    {
        var (handler, _, unitOfWork) = Build();
        handler.ThrowOnValidateBusinessRules = true;

        var result = await handler.HandleAsync(new TestDeleteByIdRequest { Data = new DeleteRequestDto { Id = 1 } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(1, unitOfWork.RollbackCallCount);
    }
}
