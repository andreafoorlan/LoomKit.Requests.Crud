namespace LoomKit.Requests.Crud.Tests.Fixtures;

public class TestEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Score { get; set; }
    public TestUser User { get; set; } = new();
}

public class TestUser
{
    public string Email { get; set; } = string.Empty;
    public List<TestRole> Roles { get; set; } = [];
}

public class TestRole
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
