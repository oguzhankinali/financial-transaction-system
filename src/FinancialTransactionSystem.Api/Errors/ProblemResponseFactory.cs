using System.Text.Json;
using FinancialTransactionSystem.Api.Resources;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace FinancialTransactionSystem.Api.Errors;

public class ProblemResponseFactory
{
    private const string ProblemContentType = "application/problem+json";

    private readonly IStringLocalizer<ErrorMessages> _localizer;

    public ProblemResponseFactory(IStringLocalizer<ErrorMessages> localizer)
    {
        _localizer = localizer;
    }

    public ObjectResult ErrorResult(HttpContext httpContext, Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = CreateProblem(httpContext, statusCode, error.Code, error.FieldErrors);

        if (error.Transaction is not null)
        {
            problem.Extensions["transactionId"] = error.Transaction.Id;
            problem.Extensions["referenceNo"] = error.Transaction.ReferenceNo;
        }

        return ToResult(problem);
    }

    public ObjectResult ModelStateResult(HttpContext httpContext, ModelStateDictionary modelState)
    {
        var fieldErrors = modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .Select(entry => new FieldError(NormalizeFieldName(entry.Key), ErrorCodes.InvalidValue))
            .ToList();

        var problem = CreateProblem(httpContext, StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed, fieldErrors);
        return ToResult(problem);
    }

    public Task WriteAsync(HttpContext httpContext, int statusCode, string code)
    {
        var problem = CreateProblem(httpContext, statusCode, code, null);
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: ProblemContentType);
    }

    public ProblemDetails UnexpectedProblem(HttpContext httpContext)
    {
        return CreateProblem(httpContext, StatusCodes.Status500InternalServerError, ErrorCodes.Unexpected, null);
    }

    private ProblemDetails CreateProblem(
        HttpContext httpContext, int statusCode, string code, IReadOnlyList<FieldError>? fieldErrors)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = _localizer[code]
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (fieldErrors is { Count: > 0 })
        {
            problem.Extensions["errors"] = fieldErrors
                .Select(error => new
                {
                    field = NormalizeFieldName(error.Field),
                    code = error.Code,
                    message = _localizer[error.Code].Value
                })
                .ToList();
        }

        return problem;
    }

    private static ObjectResult ToResult(ProblemDetails problem)
    {
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { ProblemContentType }
        };
    }

    private static string NormalizeFieldName(string fieldName)
    {
        var name = fieldName.StartsWith("$.") ? fieldName[2..] : fieldName.TrimStart('$');

        return string.IsNullOrEmpty(name) ? "body" : JsonNamingPolicy.CamelCase.ConvertName(name);
    }
}
