using System.Linq.Expressions;
using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Crud.Contracts;
using LoomKit.Requests.Crud.Projections;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseGetByIdRequest<TEntityId, TResponse, TResponseDto> : IRequest<Esit<TResponse>>
    where TResponse : BaseGetByIdResponse<TResponseDto>
{
    public required TEntityId Id { get; set; }
    public string? Selects { get; set; }
}

// response
public abstract record BaseGetByIdResponse<TResponseDto>
{
    public TResponseDto? Data { get; set; }
}

// handler
public abstract class BaseGetByIdHandler<TRepository, TEntity, TEntityId, TRequest, TResponse, TResponseDto> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRepository : IBaseRepository<TEntity, TEntityId>
    where TEntity : class
    where TRequest : BaseGetByIdRequest<TEntityId, TResponse, TResponseDto>
    where TResponse : BaseGetByIdResponse<TResponseDto>, new()
    where TResponseDto : class
{
    protected readonly TRepository _repository;

    protected BaseGetByIdHandler(TRepository repository)
    {
        _repository = repository;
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

            // get entity to match required capabilities — fetched once for resource-based
            // authorization before the projected query runs
            var entity = await _repository.GetByIdAsync(request.Id!, true);

            if (entity is null)
                return GenericErrors.NotFoundError($"{typeof(TEntity).Name} with id {request.Id} not found")
                    .ToEsit<TResponse>();

            // build query and get result
            var responseDto = await _repository.GetByIdAsync(request.Id, qIn => BuildQueryable(request, qIn), true);

            if (responseDto is null)
                return GenericErrors.GenericError("Unable to build response")
                    .ToEsit<TResponse>();

            // build response
            var response = BuildResponse(request, responseDto!);

            if (response is null)
                return GenericErrors.GenericError("Unable to build response")
                    .ToEsit<TResponse>();

            return response!.ToEsit();
        }
        catch (Exception exception)
        {
            return await HandleException(exception);
        }
    }

    protected abstract Task<Esit> AuthorizeRequest(TRequest request);

    protected abstract Task<Esit> ValidateRequest(TRequest request);

    protected abstract Expression<Func<TEntity, TResponseDto>> BuildProjection();

    protected virtual string[] DefaultSelects => [];

    protected virtual IQueryable<TResponseDto> BuildQueryable(TRequest request, IQueryable<TEntity> qIn)
    {
        // Caller-provided fields take precedence; fall back to DTO defaults; empty = full projection.
        var selects = request.Selects?.Split(",", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                      ?? DefaultSelects;

        var expression = ProjectionPruner.Prune(BuildProjection(), selects);

        return qIn.Select(expression);
    }

    protected virtual TResponse BuildResponse(TRequest request, TResponseDto responseDto)
    {
        return new TResponse()
        {
            Data = responseDto
        };
    }

    protected virtual Task<Esit<TResponse>> HandleException(Exception exception)
    {
        return GenericErrors
                .UnexpectedError(exception)
                .ToEsit<TResponse>()
                .AsTask();
    }
}
