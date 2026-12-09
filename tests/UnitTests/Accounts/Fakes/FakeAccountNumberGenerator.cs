using FinancialTransactionSystem.Application.Accounts;

namespace FinancialTransactionSystem.UnitTests.Accounts.Fakes;

public class FakeAccountNumberGenerator : IAccountNumberGenerator
{
    public int GeneratedCount { get; private set; }

    public string Generate()
    {
        GeneratedCount++;
        return GeneratedCount.ToString("D16");
    }
}
