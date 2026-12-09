using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Exceptions;

namespace FinancialTransactionSystem.UnitTests.Domain;

public class AccountTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);

    private static Account NewAccount() => Account.Create(1, "TR000000000000000001", Now);

    public static TheoryData<decimal> InvalidAmounts => new() { 0m, -1m, 10.001m };

    [Fact]
    public void Create_OpensActiveAccountWithZeroBalance()
    {
        var account = NewAccount();

        Assert.Equal(0m, account.Balance);
        Assert.True(account.IsActive);
        Assert.Equal(Now, account.CreatedAt);
    }

    [Fact]
    public void Credit_IncreasesBalance()
    {
        var account = NewAccount();

        account.Credit(100.50m);
        account.Credit(0.25m);

        Assert.Equal(100.75m, account.Balance);
    }

    [Fact]
    public void Debit_DecreasesBalance_AndAllowsEmptyingTheAccount()
    {
        var account = NewAccount();
        account.Credit(100m);

        account.Debit(40m);
        account.Debit(60m);

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Debit_MoreThanBalance_ThrowsInsufficientBalance_AndKeepsBalance()
    {
        var account = NewAccount();
        account.Credit(100m);

        var exception = Assert.Throws<DomainException>(() => account.Debit(100.01m));

        Assert.Equal(DomainErrorCodes.InsufficientBalance, exception.Code);
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void Credit_BeyondMaxBalance_ThrowsBalanceLimitExceeded_AndKeepsBalance()
    {
        var account = NewAccount();
        account.Credit(MoneyConstants.MaxBalance);

        var exception = Assert.Throws<DomainException>(() => account.Credit(0.01m));

        Assert.Equal(DomainErrorCodes.BalanceLimitExceeded, exception.Code);
        Assert.Equal(MoneyConstants.MaxBalance, account.Balance);
    }

    [Fact]
    public void Credit_HugeAmount_ThrowsBalanceLimitExceeded_InsteadOfArithmeticOverflow()
    {
        var account = NewAccount();
        account.Credit(100m);

        var exception = Assert.Throws<DomainException>(() => account.Credit(decimal.MaxValue));

        Assert.Equal(DomainErrorCodes.BalanceLimitExceeded, exception.Code);
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void Credit_UpToExactlyMaxBalance_IsAccepted()
    {
        var account = NewAccount();
        account.Credit(100m);

        account.Credit(MoneyConstants.MaxBalance - 100m);

        Assert.Equal(MoneyConstants.MaxBalance, account.Balance);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void CreditAndDebit_InvalidAmount_ThrowInvalidAmount(decimal amount)
    {
        var account = NewAccount();
        account.Credit(50m);

        var creditException = Assert.Throws<DomainException>(() => account.Credit(amount));
        var debitException = Assert.Throws<DomainException>(() => account.Debit(amount));

        Assert.Equal(DomainErrorCodes.InvalidAmount, creditException.Code);
        Assert.Equal(DomainErrorCodes.InvalidAmount, debitException.Code);
        Assert.Equal(50m, account.Balance);
    }

    [Fact]
    public void InactiveAccount_RejectsCreditAndDebit_UntilReactivated()
    {
        var account = NewAccount();
        account.Credit(100m);
        account.Deactivate();

        var creditException = Assert.Throws<DomainException>(() => account.Credit(10m));
        var debitException = Assert.Throws<DomainException>(() => account.Debit(10m));
        account.Activate();
        account.Debit(10m);

        Assert.Equal(DomainErrorCodes.AccountInactive, creditException.Code);
        Assert.Equal(DomainErrorCodes.AccountInactive, debitException.Code);
        Assert.Equal(90m, account.Balance);
    }

    [Fact]
    public void EnsureCanDebitAndCredit_CheckRulesWithoutChangingBalance()
    {
        var account = NewAccount();
        account.Credit(50m);

        account.EnsureCanDebit(50m);
        account.EnsureCanCredit(10m);
        var exception = Assert.Throws<DomainException>(() => account.EnsureCanDebit(50.01m));

        Assert.Equal(DomainErrorCodes.InsufficientBalance, exception.Code);
        Assert.Equal(50m, account.Balance);
    }
}
