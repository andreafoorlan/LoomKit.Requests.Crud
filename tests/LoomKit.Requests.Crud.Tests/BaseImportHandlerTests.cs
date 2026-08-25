using LoomKit.Requests.Crud.Models;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseImportHandlerTests
{
    private static (TestImportHandler Handler, FakeBaseRepository Repository, FakeUnitOfWork UnitOfWork) Build()
    {
        var repository = new FakeBaseRepository();
        var unitOfWork = new FakeUnitOfWork();
        return (new TestImportHandler(repository, unitOfWork), repository, unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_AuthorizeFails_CreateEntitiesNeverCalled()
    {
        var (handler, repository, _) = Build();
        handler.AuthorizeShouldFail = true;

        var result = await handler.HandleAsync(new TestImportRequest { Data = ["a", "b"] }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Empty(repository.Entities);
    }

    [Fact]
    public async Task HandleAsync_OverwriteTrue_CallsCleanBeforeCreateAndReportsDeletedCount()
    {
        var (handler, _, _) = Build();
        handler.DeleteCount = 4;

        var result = await handler.HandleAsync(new TestImportRequest { Data = ["a", "b"], Overwrite = true }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Value!.ItemsDeleted);
        Assert.Equal(2, result.Value!.ItemsCreated);
    }

    [Fact]
    public async Task HandleAsync_OverwriteFalse_CleanNeverCalled()
    {
        var (handler, _, _) = Build();

        var result = await handler.HandleAsync(new TestImportRequest { Data = ["a"], Overwrite = false }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value!.ItemsDeleted);
    }

    [Fact]
    public async Task HandleAsync_Commit_RegistersSyntheticImportChange()
    {
        var (handler, _, unitOfWork) = Build();

        await handler.HandleAsync(new TestImportRequest { Data = ["a"] }, CancellationToken.None);

        var change = Assert.Single(unitOfWork.AddedChanges);
        Assert.Equal("Import", change.ChangeType);
        Assert.Equal(nameof(TestEntity), change.EntityType);
    }

    [Fact]
    public async Task HandleAsync_AuditBuilder_SuppressesPerEntityCreateAndDeleteButKeepsOthers()
    {
        var (handler, _, unitOfWork) = Build();

        await handler.HandleAsync(new TestImportRequest { Data = ["a"], Note = "bulk load" }, CancellationToken.None);

        var auditBuilder = unitOfWork.LastAuditBuilder!;
        var audit = new TestAudit();

        Assert.Null(auditBuilder(audit, new Change { EntityType = nameof(TestEntity), ChangeType = "Create" }));
        Assert.Null(auditBuilder(audit, new Change { EntityType = nameof(TestEntity), ChangeType = "Delete" }));

        var kept = auditBuilder(audit, new Change { EntityType = nameof(TestEntity), ChangeType = "Import" });
        Assert.NotNull(kept);
        Assert.Equal("bulk load", kept!.Note);
    }

    [Fact]
    public async Task HandleAsync_StartedAt_IsNotAfterFinishedAt()
    {
        var (handler, _, _) = Build();

        var result = await handler.HandleAsync(new TestImportRequest { Data = ["a"] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.StartedAt <= result.Value!.FinishedAt);
    }
}
