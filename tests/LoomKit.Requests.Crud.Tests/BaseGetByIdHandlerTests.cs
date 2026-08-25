using LoomKit.Esits.Errors;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class BaseGetByIdHandlerTests
{
    private static (TestGetByIdHandler Handler, FakeBaseRepository Repository) Build()
    {
        var repository = new FakeBaseRepository();
        repository.Entities.Add(new TestEntity
        {
            Id = 1,
            Name = "widget",
            User = new TestUser
            {
                Email = "user@example.com",
                Roles = [new TestRole { Id = 1, Name = "admin" }]
            }
        });

        return (new TestGetByIdHandler(repository), repository);
    }

    [Fact]
    public async Task HandleAsync_EntityNotFound_ReturnsNotFound()
    {
        var (handler, _) = Build();

        var result = await handler.HandleAsync(new TestGetByIdRequest { Id = 999 }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(GenericErrors.NotFound, result.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_NoSelects_UsesDefaultSelectsFromDto()
    {
        var (handler, _) = Build();

        var result = await handler.HandleAsync(new TestGetByIdRequest { Id = 1 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value!.Data!;
        // DefaultSelects = ["Id", "Name"] — nested User should not be populated.
        Assert.Equal(1, dto.Id);
        Assert.Equal("widget", dto.Name);
        Assert.Equal(string.Empty, dto.User.Email);
    }

    [Fact]
    public async Task HandleAsync_ExplicitSelects_PrunesToRequestedNestedAndCollectionPaths()
    {
        var (handler, _) = Build();

        var result = await handler.HandleAsync(new TestGetByIdRequest { Id = 1, Selects = "Id,User.Email,User.Roles.Name" }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value!.Data!;
        Assert.Equal(1, dto.Id);
        Assert.Equal(string.Empty, dto.Name); // not requested
        Assert.Equal("user@example.com", dto.User.Email);
        Assert.Single(dto.User.Roles);
        Assert.Equal("admin", dto.User.Roles[0].Name);
        Assert.Equal(0, dto.User.Roles[0].Id); // not requested
    }

    [Fact]
    public async Task HandleAsync_EmptyDefaultSelects_ReturnsFullProjection()
    {
        var repository = new FakeBaseRepository();
        repository.Entities.Add(new TestEntity { Id = 1, Name = "widget" });
        var handler = new AllFieldsGetByIdHandler(repository);

        var result = await handler.HandleAsync(new TestGetByIdRequest { Id = 1 }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("widget", result.Value!.Data!.Name);
    }

    // DefaultSelects overridden to [] (full projection), unlike the base fixture handler.
    private sealed class AllFieldsGetByIdHandler(FakeBaseRepository repository) : TestGetByIdHandler(repository)
    {
        protected override string[] DefaultSelects => [];
    }
}
