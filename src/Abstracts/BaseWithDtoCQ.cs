using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseRequestWithDto<TRequestDto, TResponse, TResponseDto> : IRequest<Esit<TResponse>>
    where TResponse : BaseResponseWithDto<TResponseDto>
{
    public required TRequestDto Data { get; set; }
    public string? Note { get; set; }
}

// response
public abstract record BaseResponseWithDto<TResponseDto>
{
    public TResponseDto? Data { get; set; }
}

// handler
public abstract class BaseHandlerWithDto<TRequest, TRequestDto, TResponse, TResponseDto> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRequest : BaseRequestWithDto<TRequestDto, TResponse, TResponseDto>
    where TResponse : BaseResponseWithDto<TResponseDto>, new()
{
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

            // process request into response
            var processRequestEsit = await ProcessRequest(request);

            // handle business logic esit
            if (processRequestEsit.IsFailure)
                return processRequestEsit.Error!
                    .ToEsit<TResponse>();

            // get response
            var response = processRequestEsit.Value;

            if (response is null)
                return GenericErrors.GenericError("Unable to build response")
                    .ToEsit<TResponse>();

            //
            return response.ToEsit();

        }
        catch (Exception exception)
        {
            //
            return await HandleException(exception);
        }
    }

    protected abstract Task<Esit> AuthorizeRequest(TRequest request);

    protected abstract Task<Esit> ValidateRequest(TRequest request);

    protected abstract Task<Esit<TResponse>> ProcessRequest(TRequest request);

    protected virtual Task<Esit<TResponse>> HandleException(Exception exception)
    {
        //
        return GenericErrors
                .UnexpectedError(exception)
                .ToEsit<TResponse>()
                .AsTask();
    }

}
