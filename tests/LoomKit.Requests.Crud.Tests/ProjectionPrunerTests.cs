using LoomKit.Requests.Crud.Projections;
using LoomKit.Requests.Crud.Tests.Fixtures;

namespace LoomKit.Requests.Crud.Tests;

public class ProjectionPrunerTests
{
    private static TestEntity Entity() => new()
    {
        Id = 1,
        Name = "widget",
        User = new TestUser
        {
            Email = "user@example.com",
            Roles = [new TestRole { Id = 1, Name = "admin" }, new TestRole { Id = 2, Name = "viewer" }]
        }
    };

    private static TestEntityDto Project(string[] selects)
    {
        var pruned = ProjectionPruner.Prune(TestEntityDto.Projection, selects);
        var compiled = pruned.Compile();
        return compiled(Entity());
    }

    [Fact]
    public void Prune_EmptySelects_ReturnsOriginalExpressionUnchanged()
    {
        // TestEntityDto.Projection builds a new expression tree on every access,
        // so capture the exact instance passed in and compare against that.
        var projection = TestEntityDto.Projection;

        var pruned = ProjectionPruner.Prune(projection, []);

        Assert.Same(projection, pruned);
    }

    [Fact]
    public void Prune_LeafPath_KeepsOnlyRequestedTopLevelMembers()
    {
        var dto = Project(["Id"]);

        Assert.Equal(1, dto.Id);
        Assert.Equal(string.Empty, dto.Name);
        Assert.Equal(string.Empty, dto.User.Email);
    }

    [Fact]
    public void Prune_NestedObjectPath_DescendsAndPrunesCorrectly()
    {
        var dto = Project(["User.Email"]);

        Assert.Equal(0, dto.Id);
        Assert.Equal("user@example.com", dto.User.Email);
        Assert.Empty(dto.User.Roles);
    }

    [Fact]
    public void Prune_CollectionPath_PrunesInsideSelectSubExpression()
    {
        var dto = Project(["User.Roles.Name"]);

        Assert.Equal(2, dto.User.Roles.Count);
        Assert.All(dto.User.Roles, r => Assert.Equal(0, r.Id));
        Assert.Equal(["admin", "viewer"], dto.User.Roles.Select(r => r.Name));
    }

    [Fact]
    public void Prune_PathMatching_IsCaseInsensitive()
    {
        var dto = Project(["id", "NAME"]);

        Assert.Equal(1, dto.Id);
        Assert.Equal("widget", dto.Name);
    }
}
