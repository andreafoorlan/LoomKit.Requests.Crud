using System.Linq.Expressions;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

// Mirrors the shape a DTO implementing LoomKit.Requests.Crud.Abstractions'
// IProjectable<TEntity,TDto> would have — kept as a plain static Projection/DefaultSelects
// pair here so this test project doesn't need a cross-repo reference to that package.
public class TestEntityDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TestUserDto User { get; set; } = new();

    public static Expression<Func<TestEntity, TestEntityDto>> Projection => e => new TestEntityDto
    {
        Id = e.Id,
        Name = e.Name,
        User = new TestUserDto
        {
            Email = e.User.Email,
            Roles = e.User.Roles.Select(r => new TestRoleDto
            {
                Id = r.Id,
                Name = r.Name
            }).ToList()
        }
    };

    public static string[] DefaultSelects => ["Id", "Name"];
}

public class TestUserDto
{
    public string Email { get; set; } = string.Empty;
    public List<TestRoleDto> Roles { get; set; } = [];
}

public class TestRoleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
