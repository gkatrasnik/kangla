using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace kangla.WebApi.Timeouts;

internal static class RequestTimeoutPolicies
{
    public const string OpenAi = "openai";

    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan OpenAiTimeout = TimeSpan.FromSeconds(90);

    public static RequestTimeoutPolicy Create(TimeSpan timeout)
    {
        return new RequestTimeoutPolicy
        {
            Timeout = timeout,
            TimeoutStatusCode = StatusCodes.Status504GatewayTimeout,
            WriteTimeoutResponse = WriteTimeoutResponseAsync
        };
    }

    private static Task WriteTimeoutResponseAsync(HttpContext context)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status504GatewayTimeout,
            Type = "https://www.rfc-editor.org/rfc/rfc9110#name-504-gateway-timeout",
            Title = "The request timed out",
            Detail = "The server could not complete the request within the allowed time.",
            Instance = $"{context.Request.Method} {context.Request.Path}"
        };

        return context.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: CancellationToken.None);
    }
}
