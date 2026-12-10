using FinancialTransactionSystem.Application.Common;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FinancialTransactionSystem.Api.Swagger;

// Response bodies always carry every property (null included), so generated clients must not treat them as optional.
public class RequiredResponsePropertiesFilter : ISchemaFilter
{
    private const string ResponseSuffix = "Response";

    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema { Properties: { } properties } response || !IsResponse(context.Type))
        {
            return;
        }

        response.Required = properties.Keys.ToHashSet();
    }

    private static bool IsResponse(Type type)
    {
        return type.Name.EndsWith(ResponseSuffix, StringComparison.Ordinal)
            || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PagedResult<>));
    }
}
