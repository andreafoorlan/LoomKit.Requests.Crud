using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record SimpleRequest : BaseRequest<SimpleResponse>;

public record SimpleResponse : BaseResponse
{
    public string? Value { get; set; }
}

public class TestBaseHandler : BaseHandler<SimpleRequest, SimpleResponse>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public bool ProcessShouldFail { get; set; }
    public bool ProcessReturnsNull { get; set; }
    public bool ProcessShouldThrow { get; set; }
    public bool AuthorizeCalled { get; private set; }
    public bool ValidateCalled { get; private set; }
    public bool ProcessCalled { get; private set; }

    protected override Task<Esit> AuthorizeRequest(SimpleRequest request)
    {
        AuthorizeCalled = true;
        return AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();
    }

    protected override Task<Esit> ValidateRequest(SimpleRequest request)
    {
        ValidateCalled = true;
        return ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();
    }

    protected override Task<Esit<SimpleResponse>> ProcessRequest(SimpleRequest request)
    {
        ProcessCalled = true;

        if (ProcessShouldThrow)
            throw new InvalidOperationException("boom");

        if (ProcessShouldFail)
            return GenericErrors.GenericError("process failed").ToEsit<SimpleResponse>().AsTask();

        if (ProcessReturnsNull)
            return Esit.Success<SimpleResponse>(null!).AsTask();

        return new SimpleResponse { Value = "ok" }.ToEsit().AsTask();
    }
}
