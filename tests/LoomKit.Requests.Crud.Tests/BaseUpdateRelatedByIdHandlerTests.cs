using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseUpdateRelatedByIdHandlerTests
{
    private static (TestUpdateRelatedByIdHandler Handler, FakeBaseRepository PrincipalRepository, FakeBaseRepository RelatedRepository, FakeUnitOfWork UnitOfWork) Build()
    {
        var principalRepository = new FakeBaseRepository();
        principalRepository.Entities.Add(new TestEntity { Id = 1, Name = "principal" });

        var relatedRepository = new FakeBaseRepository();
        relatedRepository.Entities.AddRange([
            new TestEntity { Id = 10, Name = "A" },
            new TestEntity { Id = 20, Name = "B" },
            new TestEntity { Id = 30, Name = "C" }
        ]);

        var unitOfWork = new FakeUnitOfWork();
        var handler = new TestUpdateRelatedByIdHandler(principalRepository, relatedRepository, unitOfWork);

        return (handler, principalRepository, relatedRepository, unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_PrincipalNotFound_ReturnsNotFound()
    {
        var (handler, _, _, _) = Build();
        handler.PrincipalMissing = true;

        var result = await handler.HandleAsync(new TestUpdateRelatedByIdRequest { PrincipalId = 1, RelatedIds = [10] }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.NotFound, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_DiffsExistingAndDesired_LinksOnlyNewAndUnlinksOnlyRemoved()
    {
        var (handler, _, _, _) = Build();
        handler.ExistingRelatedIds = [10, 20]; // A, B currently linked

        // desired: B, C -> C is new (link), A is removed (unlink), B untouched
        var result = await handler.HandleAsync(new TestUpdateRelatedByIdRequest { PrincipalId = 1, RelatedIds = [20, 30] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([30], handler.LinkedCalls);
        Assert.Equal([10], handler.UnlinkedCalls);
        Assert.Equal([30], result.Value!.LinkedRelatedIds);
        Assert.Equal([10], result.Value!.UnlinkedRelatedIds);
        Assert.Equal(1, result.Value!.PrincipalId);
    }

    [Fact]
    public async Task HandleAsync_DesiredEqualsExisting_NoLinkOrUnlinkCalls()
    {
        var (handler, _, _, _) = Build();
        handler.ExistingRelatedIds = [10, 20];

        var result = await handler.HandleAsync(new TestUpdateRelatedByIdRequest { PrincipalId = 1, RelatedIds = [10, 20] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(handler.LinkedCalls);
        Assert.Empty(handler.UnlinkedCalls);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_Commits()
    {
        var (handler, _, _, unitOfWork) = Build();
        handler.ExistingRelatedIds = [10];

        var result = await handler.HandleAsync(new TestUpdateRelatedByIdRequest { PrincipalId = 1, RelatedIds = [20] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, unitOfWork.CommitCallCount);
    }
}
