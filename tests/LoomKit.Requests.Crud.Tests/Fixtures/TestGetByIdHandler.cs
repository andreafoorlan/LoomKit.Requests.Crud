using System.Linq.Expressions;
using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record TestGetByIdRequest : BaseGetByIdRequest<int, TestGetByIdResponse, TestEntityDto>;

public record TestGetByIdResponse : BaseGetByIdResponse<TestEntityDto>;

public class TestGetByIdHandler : BaseGetByIdHandler<FakeBaseRepository, TestEntity, int, TestGetByIdRequest, TestGetByIdResponse, TestEntityDto>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }

    public TestGetByIdHandler(FakeBaseRepository repository) : base(repository) { }

    protected override Task<Esit> AuthorizeRequest(TestGetByIdRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestGetByIdRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Expression<Func<TestEntity, TestEntityDto>> BuildProjection() => TestEntityDto.Projection;

    protected override string[] DefaultSelects => TestEntityDto.DefaultSelects;
}
