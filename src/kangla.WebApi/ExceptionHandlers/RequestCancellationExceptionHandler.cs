using Microsoft.AspNetCore.Diagnostics;

namespace kangla.WebApi.ExceptionHandlers;

internal sealed class RequestCancellationExceptionHandler : IExceptionHandler
{
    private readonly ILogger<RequestCancellationExceptionHandler> _logger;

    public RequestCancellationExceptionHandler(ILogger<RequestCancellationExceptionHandler> logger)
    {
        _logger = logger;
    }

    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not OperationCanceledException || !httpContext.RequestAborted.IsCancellationRequested)
        {
            return ValueTask.FromResult(false);
        }

        _logger.LogDebug(
            "Request {Method} {Path} was cancelled before it completed.",
            httpContext.Request.Method,
            httpContext.Request.Path);

        return ValueTask.FromResult(true);
    }
}
