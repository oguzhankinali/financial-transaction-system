using FinancialTransactionSystem.Api.Constants;
using Microsoft.Net.Http.Headers;

namespace FinancialTransactionSystem.Api.Security;

public static class CorsSetup
{
    public static IServiceCollection AddWebCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection(CorsConstants.AllowedOriginsKey).Get<string[]>() ?? [];

        return services.AddCors(options => options.AddPolicy(CorsConstants.PolicyName, policy => policy
            .WithOrigins(origins)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch)
            .WithHeaders(
                HeaderNames.Authorization,
                HeaderNames.ContentType,
                HeaderNames.AcceptLanguage,
                RequestHeaders.IdempotencyKey)
            .WithExposedHeaders(HeaderNames.RetryAfter)));
    }
}
