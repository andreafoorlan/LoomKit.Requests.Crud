using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseUpdateByIdHandlerTests
{
    private static (TestUpdateByIdHandler Handler, FakeBaseRepository Repository, FakeUnitOfWork UnitOfWork) Build()
    {
        var repository = new FakeBaseRepository();
        repository.Entities.Add(new TestEntity { Id = 1, Name = "original" });
        var unitOfWork = new FakeUnitOfWork();
        return (new TestUpdateByIdHandler(repository, unitOfWork), repository, unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_EntityNotFound_ReturnsNotFound()
    {
        var (handler, _, _) = Build();

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 999, Name = "x" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.NotFound, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ValidateBusinessRulesFails_UpdateEntityNeverCalled()
    {
        var (handler, _, _) = Build();
        handler.ValidateBusinessRulesShouldFail = true;

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 1, Name = "changed" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Null(handler.LastBeforeCommitArgs);
    }

    [Fact]
    public async Task HandleAsync_CloneEntity_CapturesPreMutationSnapshot()
    {
        var (handler, _, _) = Build();

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 1, Name = "changed" } }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(handler.LastBeforeCommitArgs);
        Assert.Equal("original", handler.LastBeforeCommitArgs!.Value.Original.Name);
        Assert.Equal("changed", handler.LastBeforeCommitArgs!.Value.Updated.Name);
    }

    [Fact]
    public async Task HandleAsync_UpdateEntityFails_CommitNeverCalled()
    {
        var (handler, _, unitOfWork) = Build();
        handler.UpdateEntityShouldFail = true;

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 1, Name = "changed" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, unitOfWork.CommitCallCount);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_MapsUpdatedEntityAndCommitsWithNote()
    {
        var (handler, _, unitOfWork) = Build();

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 1, Name = "changed" }, Note = "renamed" }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("changed", result.Value!.Data!.Name);
        Assert.Equal(1, unitOfWork.CommitCallCount);

        var audit = new TestAudit();
        var stamped = unitOfWork.LastAuditBuilder!(audit, new LoomKit.Requests.Crud.Models.Change());
        Assert.Equal("renamed", stamped!.Note);
    }

    [Fact]
    public async Task HandleAsync_ExceptionDuringUpdate_RollsBack()
    {
        var (handler, _, unitOfWork) = Build();
        handler.ThrowOnUpdateEntity = true;

        var result = await handler.HandleAsync(new TestUpdateByIdRequest { Data = new UpdateRequestDto { Id = 1, Name = "changed" } }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(1, unitOfWork.RollbackCallCount);
    }
}
