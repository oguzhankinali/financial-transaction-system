using FinancialTransactionSystem.Api.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FinancialTransactionSystem.Api.Swagger;

// Changes only the document: authentication and header validation stay where they are.
public class ApiOperationFilter : IOperationFilter
{
    private const string BearerScheme = "Bearer";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var isAnonymous = context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (!isAnonymous)
        {
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
                }
            ];
        }

        var idempotencyKeys = (operation.Parameters ?? [])
            .OfType<OpenApiParameter>()
            .Where(parameter => parameter.In == ParameterLocation.Header
                && string.Equals(parameter.Name, RequestHeaders.IdempotencyKey, StringComparison.OrdinalIgnoreCase));

        foreach (var header in idempotencyKeys)
        {
            header.Name = RequestHeaders.IdempotencyKey;
            header.Required = true;
        }
    }
}
