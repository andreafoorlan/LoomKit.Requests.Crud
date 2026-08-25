using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Crud.Contracts;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseUpdateRelatedByIdRequest<TPrincipalId, TRelatedId, TResponse> : IRequest<Esit<TResponse>>
    where TResponse : BaseUpdateRelatedByIdResponse<TPrincipalId, TRelatedId>
{
    public TPrincipalId? PrincipalId { get; set; }
    public List<TRelatedId>? RelatedIds { get; set; }
    public string? Note { get; set; }
}

// response
public record BaseUpdateRelatedByIdResponse<TPrincipalId, TRelatedId>
{
    public TPrincipalId? PrincipalId { get; set; }
    public List<TRelatedId>? LinkedRelatedIds { get; set; }
    public List<TRelatedId>? UnlinkedRelatedIds { get; set; }
}

// handler
public abstract class BaseUpdateRelatedByIdHandler<TPrincipalRepository, TRelatedRepository, TPrincipal, TPrincipalId, TRelated, TRelatedId, TRequest, TResponse, TAuditable, TAudit> : IRequestHandler<TRequest, Esit<TResponse>>
    where TPrincipalRepository : IBaseRepository<TPrincipal, TPrincipalId>
    where TRelatedRepository : IBaseRepository<TRelated, TRelatedId>
    where TPrincipal : class
    where TRelated : class
    where TRequest : BaseUpdateRelatedByIdRequest<TPrincipalId, TRelatedId, TResponse>
    where TResponse : BaseUpdateRelatedByIdResponse<TPrincipalId, TRelatedId>, new()
    where TAudit : BaseAuditWithNote
{
    protected readonly TPrincipalRepository _principalRepository;
    protected readonly TRelatedRepository _relatedRepository;
    protected readonly IUnitOfWork<TAuditable, TAudit> _unitOfWork;

    protected BaseUpdateRelatedByIdHandler(TPrincipalRepository principalRepository, TRelatedRepository relatedRepository, IUnitOfWork<TAuditable, TAudit> unitOfWork)
    {
        // deps
        _principalRepository = principalRepository;
        _relatedRepository = relatedRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Esit<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // authorize request
            var authorizationEsit = await AuthorizeRequest(request);

            if (authorizationEsit.IsFailure)
                return authorizationEsit.Error!
                    .ToEsit<TResponse>();

            // validate request
            var validationEsit = await ValidateRequest(request);

            if (validationEsit.IsFailure)
                return validationEsit.Error!
                    .ToEsit<TResponse>();

            // load principal
            var principal = await LoadPrincipal(request);

            if (principal is null)
                return GenericErrors.NotFoundError($"{typeof(TPrincipal).Name} with id {request.PrincipalId} not found")
                    .ToEsit<TResponse>();

            // load existing related using entity id
            var existingRelateds = await LoadExistingRelateds(request, principal);
            var desiredRelateds = await LoadDesiredRelateds(request, principal);

            // build existing related ids
            var existingRelatedIds = existingRelateds
                .Select(r => BuildRelatedId(r))
                .ToList();

            // build desired related ids
            var desiredRelatedIds = desiredRelateds
                .Select(r => BuildRelatedId(r))
                .ToList();

            // calculate related to be linked
            var toBeLinkedRelatedIds = desiredRelatedIds
                .Except(existingRelatedIds)
                .ToList();

            // get related to be linked
            var toBeLinkedRelateds = desiredRelateds
                .Where(r => toBeLinkedRelatedIds.Contains(BuildRelatedId(r)))
                .ToList();

            // link not already linked relateds
            foreach (var toBeLinkedRelated in toBeLinkedRelateds)
                await LinkRelatedToPrincipal(principal, toBeLinkedRelated, request);

            // calculate related to be unlinked
            var toBeUnlinkedRelatedIds = existingRelatedIds
                .Except(desiredRelatedIds)
                .ToList();

            // build to be unlinked related list
            var toBeUnlinkedRelateds = existingRelateds
                .Where(related => toBeUnlinkedRelatedIds.Contains(BuildRelatedId(related)))
                .ToList();

            // delete needed unlinked
            foreach (var toBeUnlinkedRelated in toBeUnlinkedRelateds)
                await UnlinkRelatedFromPrincipal(principal, toBeUnlinkedRelated, request);

            // build before commit notifications (for side effects)
            await BeforeCommitActivities(request, toBeLinkedRelatedIds, toBeUnlinkedRelatedIds);

            // commit
            await Commit(request);

            // build after commit notifications (for queues)
            await AfterCommitActivities(request, toBeLinkedRelatedIds, toBeUnlinkedRelatedIds);

            // build response
            var response = BuildResponse(request, toBeLinkedRelatedIds, toBeUnlinkedRelatedIds);

            if (response is null)
                return GenericErrors.GenericError("Unable to build response")
                    .ToEsit<TResponse>();

            //
            return response.ToEsit();
        }
        catch (Exception exception)
        {
            //
            await RollBack(request);

            //
            return await HandleException(exception);
        }
    }

    protected abstract Task<Esit> AuthorizeRequest(TRequest request);

    protected abstract Task<Esit> ValidateRequest(TRequest request);

    protected abstract Task<TPrincipal?> LoadPrincipal(TRequest request);

    protected abstract Task<IEnumerable<TRelated>> LoadExistingRelateds(TRequest request, TPrincipal principal);

    protected abstract Task<IEnumerable<TRelated>> LoadDesiredRelateds(TRequest request, TPrincipal principal);

    protected abstract Task LinkRelatedToPrincipal(TPrincipal principal, TRelated related, TRequest request);

    protected abstract Task UnlinkRelatedFromPrincipal(TPrincipal principal, TRelated related, TRequest request);

    protected abstract TRelatedId BuildRelatedId(TRelated related);

    protected virtual Task BeforeCommitActivities(TRequest request, List<TRelatedId> toBeLinkedRelatedIds, List<TRelatedId> toBeUnlinkedRelatedIds)
    {
        return Task.CompletedTask;
    }

    protected virtual Task AfterCommitActivities(TRequest request, List<TRelatedId> toBeLinkedRelatedIds, List<TRelatedId> toBeUnlinkedRelatedIds)
    {
        return Task.CompletedTask;
    }

    protected virtual TResponse BuildResponse(TRequest request, List<TRelatedId> toBeLinkedRelatedIds, List<TRelatedId> toBeUnlinkedRelatedIds)
    {
        return new TResponse()
        {
            PrincipalId = request.PrincipalId,
            LinkedRelatedIds = toBeLinkedRelatedIds,
            UnlinkedRelatedIds = toBeUnlinkedRelatedIds
        };
    }

    protected virtual async Task RollBack(TRequest request)
    {
        // rollback
        await _unitOfWork.RollbackAsync();
    }

    protected virtual async Task Commit(TRequest request)
    {
        // save changes adding request note
        await _unitOfWork.CommitAsync((audit, change) =>
        {
            //
            audit.Note = request.Note;

            //
            return audit;
        });
    }

    protected virtual Task<Esit<TResponse>> HandleException(Exception exception)
    {
        //
        return GenericErrors
                .UnexpectedError(exception)
                .ToEsit<TResponse>()
                .AsTask();
    }

}
