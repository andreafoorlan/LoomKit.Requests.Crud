using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record CreateRequestDto
{
    public string? Name { get; set; }
}

public record TestCreateRequest : BaseCreateRequest<int, CreateRequestDto, TestCreateResponse, TestEntityDto>;

public record TestCreateResponse : BaseCreateResponse<TestEntityDto>;

public class TestCreateHandler : BaseCreateHandler<FakeBaseRepository, TestEntity, int, TestCreateRequest, CreateRequestDto, TestCreateResponse, TestEntityDto, TestAuditable, TestAudit>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public bool ValidateBusinessRulesShouldFail { get; set; }
    public bool CreateEntityShouldFail { get; set; }
    public bool ThrowOnCreate { get; set; }
    public bool ResponseIsNull { get; set; }
    public List<TestEntity> MapToDtoCalledWith { get; } = [];

    public TestCreateHandler(FakeBaseRepository repository, FakeUnitOfWork unitOfWork) : base(repository, unitOfWork) { }

    protected override Task<Esit> AuthorizeRequest(TestCreateRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestCreateRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateBusinessRules(TestEntity entity, TestCreateRequest request) =>
        ValidateBusinessRulesShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit<TestEntity>> CreateEntity(CreateRequestDto? data)
    {
        if (ThrowOnCreate)
            throw new InvalidOperationException("boom");

        if (CreateEntityShouldFail)
            return GenericErrors.GenericError("create failed").ToEsit<TestEntity>().AsTask();

        return new TestEntity { Id = 1, Name = data?.Name ?? string.Empty }.ToEsit().AsTask();
    }

    protected override TestEntityDto MapToDto(TestEntity entity)
    {
        MapToDtoCalledWith.Add(entity);
        return new TestEntityDto { Id = entity.Id, Name = entity.Name };
    }

    protected override TestCreateResponse BuildResponse(TestCreateRequest request, TestEntityDto responseDto)
    {
        return ResponseIsNull ? null! : base.BuildResponse(request, responseDto);
    }
}
