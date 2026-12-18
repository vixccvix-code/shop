using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Middleware;

/// <summary>
/// Turns any unhandled exception into the RFC 7807 problem+json shape the API contract
/// promises (specs/08-api-contract.md): type, title, status, detail, code.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A validator rejecting input is the client's mistake, not a server failure: 400 with the
        // field errors, in the same problem+json shape (06 §3: validation is the first behaviour).
        if (exception is FluentValidation.ValidationException validation)
        {
            var invalid = new ProblemDetails
            {
                Type = "https://httpstatuses.io/400",
                Title = "The request is not valid.",
                Status = StatusCodes.Status400BadRequest,
                Instance = httpContext.Request.Path
            };

            invalid.Extensions["code"] = "validation.failed";
            invalid.Extensions["errors"] = validation.Errors
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

            httpContext.Response.StatusCode = invalid.Status.Value;
            await httpContext.Response.WriteAsJsonAsync(invalid, options: null, contentType: "application/problem+json", cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        var problem = new ProblemDetails
        {
            Type = "https://httpstatuses.io/500",
            Title = "An unexpected error occurred.",
            Status = StatusCodes.Status500InternalServerError,
            Detail = environment.IsDevelopment() ? exception.ToString() : null,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["code"] = "server.unhandled";
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = problem.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        return true;
    }
}
