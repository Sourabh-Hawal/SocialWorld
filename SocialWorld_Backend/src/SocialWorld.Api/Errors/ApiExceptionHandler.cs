using Microsoft.AspNetCore.Diagnostics;

namespace SocialWorld.Api.Errors;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
            return true;
        }

        // Exception messages/Data can contain credentials or supplied tokens. Emit safe diagnostics once.
        logger.LogError("Unhandled request failure of type {ExceptionType}; correlation {CorrelationId}",
            exception.GetType().FullName, context.TraceIdentifier);
        await ApiProblems.WriteAsync(context, StatusCodes.Status500InternalServerError);
        return true;
    }
}
