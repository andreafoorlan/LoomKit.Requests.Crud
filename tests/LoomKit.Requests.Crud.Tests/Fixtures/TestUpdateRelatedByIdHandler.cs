using LoomKit.Esits;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record TestUpdateRelatedByIdRequest : BaseUpdateRelatedByIdRequest<int, int, BaseUpdateRelatedByIdResponse<int, int>>;

public class TestUpdateRelatedByIdHandler : BaseUpdateRelatedByIdHandler<FakeBaseRepository, FakeBaseRepository, TestEntity, int, TestEntity, int, TestUpdateRelatedByIdRequest, BaseUpdateRelatedByIdResponse<int, int>, TestAuditable, TestAudit>
{
    public bool PrincipalMissing { get; set; }
    public List<int> ExistingRelatedIds { get; set; } = [];
    public List<int> LinkedCalls { get; } = [];
    public List<int> UnlinkedCalls { get; } = [];

    public TestUpdateRelatedByIdHandler(FakeBaseRepository principalRepository, FakeBaseRepository relatedRepository, FakeUnitOfWork unitOfWork)
        : base(principalRepository, relatedRepository, unitOfWork)
    {
    }

    protected override Task<Esit> AuthorizeRequest(TestUpdateRelatedByIdRequest request) => TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(TestUpdateRelatedByIdRequest request) => TestEsitHelpers.Ok();

    protected override Task<TestEntity?> LoadPrincipal(TestUpdateRelatedByIdRequest request) =>
        Task.FromResult(PrincipalMissing ? null : _principalRepository.Entities.FirstOrDefault(e => e.Id == request.PrincipalId));

    protected override Task<IEnumerable<TestEntity>> LoadExistingRelateds(TestUpdateRelatedByIdRequest request, TestEntity principal) =>
        Task.FromResult(_relatedRepository.Entities.Where(e => ExistingRelatedIds.Contains(e.Id)));

    protected override Task<IEnumerable<TestEntity>> LoadDesiredRelateds(TestUpdateRelatedByIdRequest request, TestEntity principal) =>
        Task.FromResult(_relatedRepository.Entities.Where(e => (request.RelatedIds ?? []).Contains(e.Id)));

    protected override Task LinkRelatedToPrincipal(TestEntity principal, TestEntity related, TestUpdateRelatedByIdRequest request)
    {
        LinkedCalls.Add(related.Id);
        return Task.CompletedTask;
    }

    protected override Task UnlinkRelatedFromPrincipal(TestEntity principal, TestEntity related, TestUpdateRelatedByIdRequest request)
    {
        UnlinkedCalls.Add(related.Id);
        return Task.CompletedTask;
    }

    protected override int BuildRelatedId(TestEntity related) => related.Id;
}
