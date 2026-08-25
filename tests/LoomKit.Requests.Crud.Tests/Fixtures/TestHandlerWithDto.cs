using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;
using LoomKit.Requests.Crud.Abstracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public record SimpleDto
{
    public string? Text { get; set; }
}

public record SimpleWithDtoRequest : BaseRequestWithDto<SimpleDto, SimpleWithDtoResponse, SimpleDto>;

public record SimpleWithDtoResponse : BaseResponseWithDto<SimpleDto>;

public class TestHandlerWithDto : BaseHandlerWithDto<SimpleWithDtoRequest, SimpleDto, SimpleWithDtoResponse, SimpleDto>
{
    public bool AuthorizeShouldFail { get; set; }
    public bool ValidateShouldFail { get; set; }
    public bool ProcessShouldFail { get; set; }
    public bool ProcessReturnsNull { get; set; }
    public bool ProcessShouldThrow { get; set; }

    protected override Task<Esit> AuthorizeRequest(SimpleWithDtoRequest request) =>
        AuthorizeShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit> ValidateRequest(SimpleWithDtoRequest request) =>
        ValidateShouldFail ? TestEsitHelpers.Fail() : TestEsitHelpers.Ok();

    protected override Task<Esit<SimpleWithDtoResponse>> ProcessRequest(SimpleWithDtoRequest request)
    {
        if (ProcessShouldThrow)
            throw new InvalidOperationException("boom");

        if (ProcessShouldFail)
            return GenericErrors.GenericError("process failed").ToEsit<SimpleWithDtoResponse>().AsTask();

        if (ProcessReturnsNull)
            return Esit.Success<SimpleWithDtoResponse>(null!).AsTask();

        return new SimpleWithDtoResponse { Data = request.Data }.ToEsit().AsTask();
    }
}
