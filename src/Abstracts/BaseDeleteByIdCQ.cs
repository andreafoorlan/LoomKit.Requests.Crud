using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Crud.Contracts;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseDeleteByIdRequest<TEntityId, TRequestDto, TResponse, TResponseDto> : IRequest<Esit<TResponse>>
    where TRequestDto : BaseDtoWithId<TEntityId>
    where TResponse : BaseDeleteByIdResponse<TResponseDto>
{
    public TRequestDto? Data { get; set; }
    public string? Note { get; set; }
}

// response
public abstract record BaseDeleteByIdResponse<TResponseDto>
{
    public TResponseDto? Data { get; set; }
}

// handler
public abstract class BaseDeleteByIdHandler<TRepository, TEntity, TEntityId, TRequest, TRequestDto, TResponse, TResponseDto, TAuditable, TAudit> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRepository : IBaseRepository<TEntity, TEntityId>
    where TEntity : class
    where TRequest : BaseDeleteByIdRequest<TEntityId, TRequestDto, TResponse, TResponseDto>
    where TRequestDto : BaseDtoWithId<TEntityId>
    where TResponse : BaseDeleteByIdResponse<TResponseDto>, new()
    where TAudit : BaseAuditWithNote
{
    protected readonly TRepository _repository;
    protected readonly IUnitOfWork<TAuditable, TAudit> _unitOfWork;

    protected BaseDeleteByIdHandler(TRepository repository, IUnitOfWork<TAuditable, TAudit> unitOfWork)
    {
        // deps
        _repository = repository;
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

            // get tracked entity using id
            var entity = await _repository.GetByIdAsync(request.Data!.EntityId, false);

            if (entity is null)
                return GenericErrors.NotFoundError($"{typeof(TEntity).Name} with id {request.Data!.EntityId} not found")
                    .ToEsit<TResponse>();

            // validate request
            var validateBusinessRules = await ValidateBusinessRules(entity, request);

            if (validateBusinessRules.IsFailure)
                return validateBusinessRules.Error!
                    .ToEsit<TResponse>();

            // delete entity in repository
            entity = await _repository.DeleteAsync(entity);

            // map created entity to response dto
            var responseDto = MapToDto(entity);

            // send before commit notifications
            await BeforeCommitActivities(request, entity, responseDto);

            // commit
            await Commit(request);

            // refresh created entity to response dto
            responseDto = MapToDto(entity);

            // build after commit notifications (for queues)
            await AfterCommitActivities(request, entity, responseDto);

            // build response
            var response = BuildResponse(request, responseDto);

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

    protected abstract Task<Esit> ValidateBusinessRules(TEntity entity, TRequest request);

    /// <summary>
    /// Maps the deleted entity to the response DTO. Bring your own mapping approach —
    /// a mapping library, source-generated mapper, or plain manual code.
    /// </summary>
    protected abstract TResponseDto MapToDto(TEntity entity);

    protected virtual Task BeforeCommitActivities(TRequest request, TEntity entity, TResponseDto responseDto)
    {
        return Task.CompletedTask;
    }

    protected virtual Task AfterCommitActivities(TRequest request, TEntity entity, TResponseDto responseDto)
    {
        return Task.CompletedTask;
    }

    protected virtual TResponse BuildResponse(TRequest request, TResponseDto responseDto)
    {
        return new TResponse()
        {
            Data = responseDto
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
