using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;

namespace FinancialTransactionSystem.Api.Security;

public static class AuthenticationSetup
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(options => options.IsValid(),
                "Jwt settings are invalid. Issuer, Audience, LifetimeMinutes and a Base64 SigningKey of at least 32 bytes are required.")
            .ValidateOnStart();

        services.AddSingleton<IAccessTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwt) => Configure(options, jwt.Value));

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    private static void Configure(JwtBearerOptions options, JwtOptions jwt)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.CreateSecurityKey(),
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = SecurityConstants.TokenClockSkew,
            NameClaimType = SecurityConstants.NameClaim,
            RoleClaimType = SecurityConstants.RoleClaim
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.Headers[HeaderNames.WWWAuthenticate] = JwtBearerDefaults.AuthenticationScheme;
                return WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized, ErrorCodes.Unauthorized);
            },
            OnForbidden = context =>
                WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden, ErrorCodes.Forbidden)
        };
    }

    private static Task WriteProblemAsync(HttpContext httpContext, int statusCode, string code)
    {
        return httpContext.RequestServices
            .GetRequiredService<ProblemResponseFactory>()
            .WriteAsync(httpContext, statusCode, code);
    }
}
