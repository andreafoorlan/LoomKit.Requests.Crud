using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record TestImportRequest : BaseImportRequest<List<string>, TestImportResponse>;

public record TestImportResponse : BaseImportResponse;

public class TestImportHandler : BaseImportHandler<FakeBaseRepository, TestEntity, int, TestImportRequest, List<string>, TestImportResponse, TestAuditable, TestAudit>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public long DeleteCount { get; set; } = 2;

    public TestImportHandler(FakeBaseRepository repository, FakeUnitOfWork unitOfWork) : base(repository, unitOfWork) { }

    protected override Task<Esit> AuthorizeRequest(TestImportRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestImportRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<List<TestEntity>> PrepareEntities(TestImportRequest request)
    {
        var entities = (request.Data ?? [])
            .Select((name, i) => new TestEntity { Id = i + 1, Name = name })
            .ToList();

        return Task.FromResult(entities);
    }

    protected override Task<Esit> AuthorizeEntities(List<TestEntity> entities, TestImportRequest request) => TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateEntities(List<TestEntity> entities, TestImportRequest request) => TestEsitHelpers.Ok();

    protected override string BuildEntityRecognisableId(TestEntity entity) => entity.Name;

    protected override Task<long> CleanEntities(TestImportRequest request) => Task.FromResult(DeleteCount);

    protected override Task<long> CreateEntities(List<TestEntity> entities, TestImportRequest request)
    {
        _repository.Entities.AddRange(entities);
        return Task.FromResult((long)entities.Count);
    }
}
