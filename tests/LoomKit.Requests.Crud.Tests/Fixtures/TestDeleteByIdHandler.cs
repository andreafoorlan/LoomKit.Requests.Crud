using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record DeleteRequestDto : BaseDtoWithId<int>
{
    public required int Id { get; set; }
    public override int EntityId => Id;
}

public record TestDeleteByIdRequest : BaseDeleteByIdRequest<int, DeleteRequestDto, TestDeleteByIdResponse, TestEntityDto>;

public record TestDeleteByIdResponse : BaseDeleteByIdResponse<TestEntityDto>;

public class TestDeleteByIdHandler : BaseDeleteByIdHandler<FakeBaseRepository, TestEntity, int, TestDeleteByIdRequest, DeleteRequestDto, TestDeleteByIdResponse, TestEntityDto, TestAuditable, TestAudit>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public bool ValidateBusinessRulesShouldFail { get; set; }
    public bool ThrowOnValidateBusinessRules { get; set; }
    public List<TestEntity> MapToDtoCalledWith { get; } = [];

    public TestDeleteByIdHandler(FakeBaseRepository repository, FakeUnitOfWork unitOfWork) : base(repository, unitOfWork) { }

    protected override Task<Esit> AuthorizeRequest(TestDeleteByIdRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestDeleteByIdRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateBusinessRules(TestEntity entity, TestDeleteByIdRequest request)
    {
        if (ThrowOnValidateBusinessRules)
            throw new InvalidOperationException("boom");

        return ValidateBusinessRulesShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();
    }

    protected override TestEntityDto MapToDto(TestEntity entity)
    {
        MapToDtoCalledWith.Add(entity);
        return new TestEntityDto { Id = entity.Id, Name = entity.Name };
    }
}
