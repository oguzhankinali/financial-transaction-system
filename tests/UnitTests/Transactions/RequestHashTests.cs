using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.UnitTests.Transactions;

public class RequestHashTests
{
    [Fact]
    public void Compute_EquivalentAmounts_ProduceSameHash()
    {
        var plain = RequestHash.Compute(TransactionType.Deposit, null, 1, 100m);
        var oneDecimal = RequestHash.Compute(TransactionType.Deposit, null, 1, 100.0m);
        var twoDecimals = RequestHash.Compute(TransactionType.Deposit, null, 1, 100.00m);

        Assert.Equal(plain, oneDecimal);
        Assert.Equal(plain, twoDecimals);
    }

    [Fact]
    public void Compute_ReturnsLowercaseSha256Hex()
    {
        var hash = RequestHash.Compute(TransactionType.Withdraw, 1, null, 10.50m);

        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void Compute_DifferentTypeAccountOrAmount_ProducesDifferentHash()
    {
        var baseline = RequestHash.Compute(TransactionType.Deposit, null, 1, 100m);

        Assert.NotEqual(baseline, RequestHash.Compute(TransactionType.Withdraw, 1, null, 100m));
        Assert.NotEqual(baseline, RequestHash.Compute(TransactionType.Deposit, null, 2, 100m));
        Assert.NotEqual(baseline, RequestHash.Compute(TransactionType.Deposit, null, 1, 100.01m));
    }
}
