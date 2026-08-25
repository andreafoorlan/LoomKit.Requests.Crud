using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Crud.Abstracts;

// request
public abstract record BaseRequest<TResponse> : IRequest<Esit<TResponse>>
    where TResponse : BaseResponse
{
    public string? Note { get; set; }
}

// response
public abstract record BaseResponse { }

// handler
public abstract class BaseHandler<TRequest, TResponse> : IRequestHandler<TRequest, Esit<TResponse>>
    where TRequest : BaseRequest<TResponse>
    where TResponse : BaseResponse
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
                return processRequestEsit;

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
