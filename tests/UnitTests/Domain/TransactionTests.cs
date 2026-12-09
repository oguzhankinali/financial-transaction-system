using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.Domain.Exceptions;

namespace FinancialTransactionSystem.UnitTests.Domain;

public class TransactionTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);

    public static TheoryData<decimal> InvalidAmounts => new() { 0m, -5m, 1.234m };

    private static Transaction NewTransfer(decimal amount = 100m) =>
        Transaction.CreateTransfer("REF-1", "key-1", "hash-1", 1, 2, amount, Now);

    [Fact]
    public void CreateDeposit_HasOnlyTargetAccount_AndStartsPending()
    {
        var transaction = Transaction.CreateDeposit("REF-1", "key-1", "hash-1", 7, 250m, Now);

        Assert.Equal(TransactionType.Deposit, transaction.Type);
        Assert.Equal(TransactionStatus.Pending, transaction.Status);
        Assert.Null(transaction.SourceAccountId);
        Assert.Equal(7, transaction.TargetAccountId);
        Assert.Null(transaction.CompletedAt);
        Assert.Equal("hash-1", transaction.RequestHash);
    }

    [Fact]
    public void CreateWithdraw_HasOnlySourceAccount()
    {
        var transaction = Transaction.CreateWithdraw("REF-1", "key-1", "hash-1", 7, 250m, Now);

        Assert.Equal(TransactionType.Withdraw, transaction.Type);
        Assert.Equal(7, transaction.SourceAccountId);
        Assert.Null(transaction.TargetAccountId);
    }

    [Fact]
    public void CreateTransfer_HasBothAccounts()
    {
        var transaction = NewTransfer();

        Assert.Equal(TransactionType.Transfer, transaction.Type);
        Assert.Equal(1, transaction.SourceAccountId);
        Assert.Equal(2, transaction.TargetAccountId);
    }

    [Fact]
    public void CreateTransfer_ToSameAccount_ThrowsSameAccountTransfer()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Transaction.CreateTransfer("REF-1", "key-1", "hash-1", 3, 3, 10m, Now));

        Assert.Equal(DomainErrorCodes.SameAccountTransfer, exception.Code);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void Create_InvalidAmount_ThrowsInvalidAmount(decimal amount)
    {
        var exception = Assert.Throws<DomainException>(() => NewTransfer(amount));

        Assert.Equal(DomainErrorCodes.InvalidAmount, exception.Code);
    }

    [Fact]
    public void Create_AmountAtLimit_IsAccepted_AndAboveLimit_Throws()
    {
        var atLimit = NewTransfer(MoneyConstants.MaxTransactionAmount);
        var exception = Assert.Throws<DomainException>(() =>
            NewTransfer(MoneyConstants.MaxTransactionAmount + 0.01m));

        Assert.Equal(MoneyConstants.MaxTransactionAmount, atLimit.Amount);
        Assert.Equal(DomainErrorCodes.AmountExceedsLimit, exception.Code);
    }

    [Fact]
    public void MarkSucceeded_SetsStatusAndCompletionTime()
    {
        var transaction = NewTransfer();
        var completedAt = Now.AddSeconds(1);

        transaction.MarkSucceeded(completedAt);

        Assert.Equal(TransactionStatus.Succeeded, transaction.Status);
        Assert.Equal(completedAt, transaction.CompletedAt);
        Assert.Null(transaction.FailureCode);
    }

    [Fact]
    public void MarkFailed_StoresFailureCode()
    {
        var transaction = NewTransfer();

        transaction.MarkFailed(DomainErrorCodes.InsufficientBalance, Now.AddSeconds(1));

        Assert.Equal(TransactionStatus.Failed, transaction.Status);
        Assert.Equal(DomainErrorCodes.InsufficientBalance, transaction.FailureCode);
        Assert.NotNull(transaction.CompletedAt);
    }

    [Fact]
    public void MarkFailed_WithoutFailureCode_Throws()
    {
        var transaction = NewTransfer();

        var exception = Assert.Throws<DomainException>(() => transaction.MarkFailed(" ", Now));

        Assert.Equal(DomainErrorCodes.FailureCodeRequired, exception.Code);
        Assert.Equal(TransactionStatus.Pending, transaction.Status);
    }

    [Fact]
    public void CompletedTransaction_CannotBeChangedAgain()
    {
        var succeeded = NewTransfer();
        succeeded.MarkSucceeded(Now);
        var failed = NewTransfer();
        failed.MarkFailed(DomainErrorCodes.AccountInactive, Now);

        var afterSuccess = Assert.Throws<DomainException>(() => succeeded.MarkFailed("X", Now));
        var afterFailure = Assert.Throws<DomainException>(() => failed.MarkSucceeded(Now));

        Assert.Equal(DomainErrorCodes.TransactionAlreadyCompleted, afterSuccess.Code);
        Assert.Equal(DomainErrorCodes.TransactionAlreadyCompleted, afterFailure.Code);
        Assert.Equal(TransactionStatus.Succeeded, succeeded.Status);
        Assert.Equal(TransactionStatus.Failed, failed.Status);
    }
}
