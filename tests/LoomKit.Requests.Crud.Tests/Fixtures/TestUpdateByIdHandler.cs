using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record UpdateRequestDto : BaseDtoWithId<int>
{
    public required int Id { get; set; }
    public override int EntityId => Id;
    public string? Name { get; set; }
}

public record TestUpdateByIdRequest : BaseUpdateByIdRequest<int, UpdateRequestDto, TestUpdateByIdResponse, TestEntityDto>;

public record TestUpdateByIdResponse : BaseUpdateByIdResponse<TestEntityDto>;

public class TestUpdateByIdHandler : BaseUpdateByIdHandler<FakeBaseRepository, TestEntity, int, TestUpdateByIdRequest, UpdateRequestDto, TestUpdateByIdResponse, TestEntityDto, TestAuditable, TestAudit>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public bool ValidateBusinessRulesShouldFail { get; set; }
    public bool UpdateEntityShouldFail { get; set; }
    public bool ThrowOnUpdateEntity { get; set; }
    public List<TestEntity> MapToDtoCalledWith { get; } = [];
    public (TestEntity Original, TestEntity Updated)? LastBeforeCommitArgs { get; private set; }

    public TestUpdateByIdHandler(FakeBaseRepository repository, FakeUnitOfWork unitOfWork) : base(repository, unitOfWork) { }

    protected override TestEntity CloneEntity(TestEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Score = entity.Score,
        User = entity.User
    };

    protected override Task<Esit> AuthorizeRequest(TestUpdateByIdRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestUpdateByIdRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateBusinessRules(TestEntity entity, TestUpdateByIdRequest request) =>
        ValidateBusinessRulesShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> UpdateEntity(UpdateRequestDto data, TestEntity entity)
    {
        if (ThrowOnUpdateEntity)
            throw new InvalidOperationException("boom");

        if (UpdateEntityShouldFail)
            return TestEsitHelpers.Fail();

        entity.Name = data.Name ?? entity.Name;
        return TestEsitHelpers.Ok();
    }

    protected override TestEntityDto MapToDto(TestEntity entity)
    {
        MapToDtoCalledWith.Add(entity);
        return new TestEntityDto { Id = entity.Id, Name = entity.Name };
    }

    protected override Task BeforeCommitActivities(TestUpdateByIdRequest request, TestEntity originalEntity, TestEntity entity)
    {
        LastBeforeCommitArgs = (originalEntity, entity);
        return Task.CompletedTask;
    }
}
