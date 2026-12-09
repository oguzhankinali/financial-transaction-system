using FinancialTransactionSystem.Application.Accounts;

namespace FinancialTransactionSystem.UnitTests.Accounts;

public class AccountNumberGeneratorTests
{
    [Fact]
    public void Generate_ReturnsSixteenDigits()
    {
        var generator = new AccountNumberGenerator();

        for (var i = 0; i < 100; i++)
        {
            Assert.Matches("^[0-9]{16}$", generator.Generate());
        }
    }
}
