using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Auth.Fakes;

public class FakePasswordHashService : IPasswordHashService
{
    public int HashCount { get; private set; }

    public string Hash(string password)
    {
        HashCount++;
        return $"hashed:{password}";
    }

    public bool Verify(User user, string password) => user.PasswordHash == $"hashed:{password}";
}
