using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace SocialWorld.Api.Errors;

public static class ApiProblems
{
    public static ProblemDetails Create(HttpContext context, int status, string? title = null)
    {
        var problem = new ProblemDetails
        {
            Type = "about:blank",
            Title = title ?? ReasonPhrases.GetReasonPhrase(status),
            Status = status,
            Instance = context.Request.Path,
            Detail = status switch
            {
                400 => "One or more supplied values are invalid.",
                401 => "A valid bearer token is required.",
                403 => "You do not have permission to perform this operation.",
                404 => "The requested resource was not found.",
                405 => "This HTTP method is not supported for this resource.",
                429 => "Too many requests. Try again later.",
                _ => "The request could not be completed."
            }
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        return problem;
    }

    public static async Task WriteAsync(HttpContext context, int status, string? title = null)
    {
        context.Response.StatusCode = status;
        var problem = Create(context, status, title);
        var service = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        if (!await service.TryWriteAsync(new ProblemDetailsContext
            { HttpContext = context, ProblemDetails = problem }))
        {
            await context.Response.WriteAsJsonAsync(problem, options: null,
                contentType: "application/problem+json", cancellationToken: context.RequestAborted);
        }
    }
}
