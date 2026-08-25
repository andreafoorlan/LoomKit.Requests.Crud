using System.Linq.Expressions;
using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record TestListRequest : BaseListRequest<TestListResponse, TestEntityDto>;

public record TestListResponse : BaseListResponse<TestEntityDto>;

public class TestListHandler : BaseListHandler<FakeBaseRepository, TestEntity, int, TestListRequest, TestListResponse, TestEntityDto>
{
    public bool AuthorizeShouldFail { get; set; }

    public TestListHandler(FakeBaseRepository repository) : base(repository) { }

    protected override Task<Esit> AuthorizeRequest(TestListRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestListRequest request) => TestEsitHelpers.Ok();

    protected override IQueryable<TestEntity> ApplyDefaultOrderByToQueryable(TestListRequest request, IQueryable<TestEntity> qIn) =>
        qIn.OrderBy(e => e.Id);

    // Plain LINQ stand-in for a real filtering library: "Name=<value>" only.
    protected override IQueryable<TestEntity> ApplyRequestFilteringToQueryable(TestListRequest request, IQueryable<TestEntity> qIn)
    {
        if (request.Filters is null)
            return qIn;

        var parts = request.Filters.Split('=', 2);
        return parts.Length == 2 && parts[0] == "Name"
            ? qIn.Where(e => e.Name == parts[1])
            : qIn;
    }

    // Plain LINQ stand-in for a real ordering library: only "Score" is supported.
    protected override IQueryable<TestEntity> ApplyRequestOrderingToQueryable(TestListRequest request, IQueryable<TestEntity> qIn) =>
        request.OrderBy == "Score" ? qIn.OrderBy(e => e.Score) : qIn;

    protected override Expression<Func<TestEntity, TestEntityDto>> BuildProjection() => TestEntityDto.Projection;
}
