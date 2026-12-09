namespace FinancialTransactionSystem.Api.Constants;

public static class SecurityConstants
{
    public const string NameClaim = "unique_name";
    public const string RoleClaim = "role";
    public const int MinSigningKeyBytes = 32;
    public const string LoginRateLimitPolicy = "login";
    public const int LoginPermitLimit = 5;
    public static readonly TimeSpan LoginRateLimitWindow = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan TokenClockSkew = TimeSpan.FromSeconds(30);
}
