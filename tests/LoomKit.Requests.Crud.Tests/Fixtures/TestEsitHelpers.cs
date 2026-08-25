using LoomKit.Esits;
using LoomKit.Esits.Errors;
using LoomKit.Esits.Extensions;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public static class TestEsitHelpers
{
    public static Task<Esit> Ok() => Esit.Success().AsTask();

    public static Task<Esit> Fail(string message = "failed") => GenericErrors.GenericError(message).ToEsit().AsTask();
}
