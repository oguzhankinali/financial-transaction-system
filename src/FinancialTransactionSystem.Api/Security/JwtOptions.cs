using System.Buffers.Text;
using FinancialTransactionSystem.Api.Constants;
using Microsoft.IdentityModel.Tokens;

namespace FinancialTransactionSystem.Api.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int LifetimeMinutes { get; set; }

    public string SigningKey { get; set; } = string.Empty;

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(Issuer)
            && !string.IsNullOrWhiteSpace(Audience)
            && LifetimeMinutes > 0
            && Base64.IsValid(SigningKey, out var keyLength)
            && keyLength >= SecurityConstants.MinSigningKeyBytes;
    }

    public SymmetricSecurityKey CreateSecurityKey()
    {
        return new SymmetricSecurityKey(Convert.FromBase64String(SigningKey));
    }
}
