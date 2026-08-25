using System.Linq.Expressions;
using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Crud.Contracts;
using LoomKit.Requests.Crud.Projections;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseListRequest<TResponse, TResponseDto> : IRequest<Esit<TResponse>>
    where TResponse : BaseListResponse<TResponseDto>
{
    public string? Selects { get; set; }
    public string? Filters { get; set; }
    public string? OrderBy { get; set; }
    public int? PageSize { get; set; }
    public int? PageNumber { get; set; }
}

// response
public abstract record BaseListResponse<TResponseDto>
{
    public List<TResponseDto>? Data { get; set; }

    public int? ItemsCount { get; set; }
    public int? ItemsTotal { get; set; }
    public int? PageSize { get; set; }
    public int? PageNumber { get; set; }
    public int? PagesTotal { get; set; }
}

// handler
public abstract class BaseListHandler<TRepository, TEntity, TEntityId, TRequest, TResponse, TResponseDto> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRepository : IBaseRepository<TEntity, TEntityId>
    where TEntity : class
    where TRequest : BaseListRequest<TResponse, TResponseDto>
    where TResponse : BaseListResponse<TResponseDto>, new()
    where TResponseDto : class
{
    protected readonly TRepository _repository;

    protected BaseListHandler(TRepository repository)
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

            // build response
            var response = await BuildResponse(request);

            if (response is null)
                return GenericErrors.GenericError("Unable to build response")
                    .ToEsit<TResponse>();

            return response.ToEsit();
        }
        catch (Exception exception)
        {
            return await HandleException(exception);
        }
    }


    protected abstract Task<Esit> AuthorizeRequest(TRequest request);

    protected abstract Task<Esit> ValidateRequest(TRequest request);

    protected abstract IQueryable<TEntity> ApplyDefaultOrderByToQueryable(TRequest request, IQueryable<TEntity> qIn);

    /// <summary>
    /// Applies the request's <c>Filters</c> to the queryable. There's no built-in filter
    /// parser — bring your own (a query-string filtering library, a fixed set of allowed
    /// filters, or return <paramref name="qIn"/> unchanged if you don't support filtering).
    /// </summary>
    protected abstract IQueryable<TEntity> ApplyRequestFilteringToQueryable(TRequest request, IQueryable<TEntity> qIn);

    /// <summary>
    /// Applies the request's <c>OrderBy</c> to the queryable. There's no built-in order-by
    /// parser — bring your own (a query-string ordering library, a fixed set of allowed
    /// sort fields, or return <paramref name="qIn"/> unchanged if you don't support it).
    /// </summary>
    protected abstract IQueryable<TEntity> ApplyRequestOrderingToQueryable(TRequest request, IQueryable<TEntity> qIn);

    protected virtual IQueryable<TEntity> ApplyRequestPagingToQueryable(TRequest request, IQueryable<TEntity> qIn)
    {
        var pageNumber = request.PageNumber ?? 1;
        var pageSize = request.PageSize ?? 50;

        return qIn.Skip((pageNumber - 1) * pageSize).Take(pageSize);
    }

    protected abstract Expression<Func<TEntity, TResponseDto>> BuildProjection();

    protected virtual string[] DefaultSelects => [];

    protected virtual IQueryable<TResponseDto> ApplyRequestProjectionToQueryable(TRequest request, IQueryable<TEntity> qIn)
    {
        // Caller-provided fields take precedence; fall back to DTO defaults; empty = full projection.
        var selects = request.Selects?.Split(",", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                      ?? DefaultSelects;

        var expression = ProjectionPruner.Prune(BuildProjection(), selects);

        return qIn.Select(expression);
    }

    protected virtual async Task<TResponse> BuildResponse(TRequest request)
    {
        var itemsTotal = 0;

        var responseDtos = await _repository.ListAsync(qIn =>
        {
            qIn = ApplyRequestFilteringToQueryable(request, qIn);
            qIn = ApplyDefaultOrderByToQueryable(request, qIn);
            qIn = ApplyRequestOrderingToQueryable(request, qIn);

            itemsTotal = qIn.Count();

            qIn = ApplyRequestPagingToQueryable(request, qIn);

            return ApplyRequestProjectionToQueryable(request, qIn);

        }, true);

        var pageNumber = request.PageNumber ?? 1;
        var pageSize = request.PageSize ?? 50;

        int pagesTotalReminder = itemsTotal % pageSize;
        int pagesTotal = itemsTotal / pageSize;

        var data = responseDtos.ToList();

        return new TResponse()
        {
            Data = data,
            ItemsCount = data.Count,
            ItemsTotal = itemsTotal,
            PageNumber = pageNumber,
            PageSize = pageSize,
            PagesTotal = pagesTotalReminder == 0 ? pagesTotal : pagesTotal + 1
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
