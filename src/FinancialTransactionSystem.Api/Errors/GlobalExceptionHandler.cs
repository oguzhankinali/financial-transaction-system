using Microsoft.AspNetCore.Diagnostics;

namespace FinancialTransactionSystem.Api.Errors;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        _logger.LogError(exception, "Unhandled exception. TraceId {TraceId}", httpContext.TraceIdentifier);

        var factory = httpContext.RequestServices.GetRequiredService<ProblemResponseFactory>();
        var problem = factory.UnexpectedProblem(httpContext);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);

        return true;
    }
}
