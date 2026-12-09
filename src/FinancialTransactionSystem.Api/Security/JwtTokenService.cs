using System.Security.Claims;
using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FinancialTransactionSystem.Api.Security;

public class JwtTokenService : IAccessTokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public AccessToken Create(User user)
    {
        var now = _timeProvider.GetUtcDateTime();
        var expiresAt = now.AddMinutes(_options.LifetimeMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(SecurityConstants.NameClaim, user.UserName),
                new Claim(SecurityConstants.RoleClaim, user.Role.ToString())
            ]),
            SigningCredentials = new SigningCredentials(_options.CreateSecurityKey(), SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
