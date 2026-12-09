using System.Globalization;
using System.Threading.RateLimiting;
using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Constants;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace FinancialTransactionSystem.Api.Security;

public static class LoginRateLimitSetup
{
    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(SecurityConstants.LoginRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = SecurityConstants.LoginPermitLimit,
                        Window = SecurityConstants.LoginRateLimitWindow
                    }));

            options.OnRejected = async (context, _) =>
            {
                var httpContext = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    httpContext.Response.Headers[HeaderNames.RetryAfter] =
                        ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                await httpContext.RequestServices
                    .GetRequiredService<ProblemResponseFactory>()
                    .WriteAsync(httpContext, StatusCodes.Status429TooManyRequests, ErrorCodes.TooManyRequests);
            };
        });
    }
}
