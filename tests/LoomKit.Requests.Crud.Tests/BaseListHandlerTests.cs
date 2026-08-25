using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseListHandlerTests
{
    private static (TestListHandler Handler, FakeBaseRepository Repository) Build(int count = 5)
    {
        var repository = new FakeBaseRepository();
        for (var i = 1; i <= count; i++)
        {
            repository.Entities.Add(new TestEntity
            {
                Id = i,
                Name = $"item-{i}",
                Score = count - i, // descending scores so ordering-by-Score is observable
                User = new TestUser { Email = $"user{i}@example.com" }
            });
        }

        return (new TestListHandler(repository), repository);
    }

    [Fact]
    public async Task HandleAsync_AuthorizeFails_ReturnsError()
    {
        var (handler, _) = Build();
        handler.AuthorizeShouldFail = true;

        var result = await handler.HandleAsync(new TestListRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task HandleAsync_ItemsTotal_ReflectsFilteredCountBeforePaging()
    {
        var (handler, _) = Build(count: 10);

        var result = await handler.HandleAsync(new TestListRequest { PageNumber = 1, PageSize = 3 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(10, result.Value!.ItemsTotal);
        Assert.Equal(3, result.Value!.ItemsCount);
        Assert.Equal(3, result.Value!.Data!.Count);
    }

    [Fact]
    public async Task HandleAsync_ItemsTotal_ReflectsFilteredSetEvenWhenSmallerThanUnfiltered()
    {
        var (handler, _) = Build(count: 10);

        var result = await handler.HandleAsync(new TestListRequest { Filters = "Name=item-1", PageSize = 50 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.ItemsTotal);
        Assert.Single(result.Value!.Data!);
    }

    [Theory]
    [InlineData(10, 3, 4)] // remainder -> rounds up
    [InlineData(9, 3, 3)]  // exact division
    public async Task HandleAsync_PagesTotal_RoundsUpOnRemainder(int total, int pageSize, int expectedPages)
    {
        var (handler, _) = Build(count: total);

        var result = await handler.HandleAsync(new TestListRequest { PageSize = pageSize }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedPages, result.Value!.PagesTotal);
    }

    [Fact]
    public async Task HandleAsync_Data_IsBuiltFromProjectionExpression_NotAFullEntityMap()
    {
        var (handler, _) = Build(count: 1);

        var result = await handler.HandleAsync(new TestListRequest { Selects = "Id,User.Email" }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = Assert.Single(result.Value!.Data!);

        // Only the requested paths went through the real Projection expression + ProjectionPruner —
        // a leftover full-entity map (e.g. via a mapping library) would also populate Name.
        Assert.Equal(1, dto.Id);
        Assert.Equal(string.Empty, dto.Name);
        Assert.Equal("user1@example.com", dto.User.Email);
    }

    [Fact]
    public async Task HandleAsync_DefaultOrderBy_IsAlwaysApplied()
    {
        var (handler, _) = Build(count: 3);

        var result = await handler.HandleAsync(new TestListRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([1, 2, 3], result.Value!.Data!.Select(d => d.Id));
    }

    [Fact]
    public async Task HandleAsync_ExplicitOrderBy_OverridesDefaultOrder()
    {
        var (handler, _) = Build(count: 3); // scores are [2,1,0] for ids [1,2,3]

        var result = await handler.HandleAsync(new TestListRequest { OrderBy = "Score", PageSize = 3 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([3, 2, 1], result.Value!.Data!.Select(d => d.Id));
    }

    [Fact]
    public async Task HandleAsync_DefaultPaging_UsesSkipTakeWithoutOverride()
    {
        var (handler, _) = Build(count: 5);

        var result = await handler.HandleAsync(new TestListRequest { PageNumber = 2, PageSize = 2 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([3, 4], result.Value!.Data!.Select(d => d.Id));
    }
}
