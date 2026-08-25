using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Crud.Contracts;
using LoomKit.Requests.Crud.Models;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseImportRequest<TRequestDto, TResponse> : IRequest<Esit<TResponse>>
    where TResponse : BaseImportResponse
{
    public TRequestDto? Data { get; set; }
    public string? Source { get; set; }
    public bool? Overwrite { get; set; }
    public string? Note { get; set; }
}

// response
public abstract record BaseImportResponse
{
    public string? EntityType { get; set; }

    public string? Source { get; set; }
    public bool? Overwrite { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }

    public long ItemsCreated { get; set; }
    public long ItemsDeleted { get; set; }
}

public abstract class BaseImportHandler<TRepository, TEntity, TEntityId, TRequest, TRequestDto, TResponse, TAuditable, TAudit> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRepository : IBaseRepository<TEntity, TEntityId>
    where TEntity : class
    where TRequest : BaseImportRequest<TRequestDto, TResponse>
    where TResponse : BaseImportResponse, new()
    where TAudit : BaseAuditWithNote
{
    protected readonly TRepository _repository;
    protected readonly IUnitOfWork<TAuditable, TAudit> _unitOfWork;

    protected BaseImportHandler(TRepository repository, IUnitOfWork<TAuditable, TAudit> unitOfWork)
    {
        // deps
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Esit<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        // initialize response
        var response = new TResponse()
        {
            EntityType = typeof(TEntity).Name,
            Source = request.Source,
            Overwrite = request.Overwrite,
            StartedAt = DateTime.Now,
            ItemsCreated = 0,
            ItemsDeleted = 0
        };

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

            // prepare entities
            var entities = await PrepareEntities(request);

            // authorize entities
            var authorizeEntitiesEsit = await AuthorizeEntities(entities, request);

            if (authorizeEntitiesEsit.IsFailure)
                return authorizeEntitiesEsit.Error!
                    .ToEsit<TResponse>();

            // validate entitites
            var validateEntitiesEsit = await ValidateEntities(entities, request);

            if (validateEntitiesEsit.IsFailure)
                return validateEntitiesEsit.Error!
                    .ToEsit<TResponse>();

            // if overwrite, bulk delete current entities by source
            if (request.Overwrite ?? false)
            {
                response.ItemsDeleted = await CleanEntities(request);
            }

            // bulk insert new entities
            response.ItemsCreated = await CreateEntities(entities, request);

            // update response
            response.FinishedAt = DateTime.Now;

            // build before commit notifications (for side effects)
            await BeforeCommitActivities(request, entities, response);

            // commit
            await Commit(request, response);

            // build after commit notifications (for queues)
            await AfterCommitActivities(request, entities, response);

            //
            return Esit.Success(response);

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

    protected abstract Task<List<TEntity>> PrepareEntities(TRequest request);

    protected abstract Task<Esit> AuthorizeEntities(List<TEntity> entities, TRequest request);

    protected abstract Task<Esit> ValidateEntities(List<TEntity> entities, TRequest request);

    protected abstract string BuildEntityRecognisableId(TEntity entity);

    protected abstract Task<long> CleanEntities(TRequest request);

    protected abstract Task<long> CreateEntities(List<TEntity> entities, TRequest request);

    protected virtual Task BeforeCommitActivities(TRequest request, IEnumerable<TEntity> entities, TResponse response)
    {
        return Task.CompletedTask;
    }

    protected virtual Task AfterCommitActivities(TRequest request, IEnumerable<TEntity> entities, TResponse response)
    {
        return Task.CompletedTask;
    }

    protected virtual async Task RollBack(TRequest request)
    {
        // rollback
        await _unitOfWork.RollbackAsync();
    }

    protected virtual async Task Commit(TRequest request, TResponse response)
    {
        // add import TEntity change
        await _unitOfWork.AddChangesAsync([
            new Change()
            {
                ChangeType = "Import",
                EntityType = typeof(TEntity).Name,
                Before = null,
                After = response
            }
        ]);

        // save changes adding request note
        await _unitOfWork.CommitAsync((audit, change) =>
        {
            // do not save create or delete changes of the entity
            if (change.EntityType == typeof(TEntity).Name && (change.ChangeType == "Create" || change.ChangeType == "Delete"))
                return null;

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
