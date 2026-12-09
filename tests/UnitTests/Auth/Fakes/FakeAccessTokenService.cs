using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Auth.Fakes;

public class FakeAccessTokenService : IAccessTokenService
{
    public static readonly DateTime ExpiresAt = new(2026, 12, 9, 11, 0, 0, DateTimeKind.Utc);

    public AccessToken Create(User user) => new($"token-for-{user.UserName}", ExpiresAt);
}
