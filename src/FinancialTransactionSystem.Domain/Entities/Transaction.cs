using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.Domain.Exceptions;
using FinancialTransactionSystem.Domain.Rules;

namespace FinancialTransactionSystem.Domain.Entities;

public class Transaction
{
    private Transaction()
    {
    }

    public long Id { get; private set; }
    public string ReferenceNo { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public long? SourceAccountId { get; private set; }
    public long? TargetAccountId { get; private set; }
    public string? FailureCode { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public static Transaction CreateDeposit(
        string referenceNo, string idempotencyKey, string requestHash,
        long targetAccountId, decimal amount, DateTime utcNow)
    {
        return Create(TransactionType.Deposit, referenceNo, idempotencyKey, requestHash,
            null, targetAccountId, amount, utcNow);
    }

    public static Transaction CreateWithdraw(
        string referenceNo, string idempotencyKey, string requestHash,
        long sourceAccountId, decimal amount, DateTime utcNow)
    {
        return Create(TransactionType.Withdraw, referenceNo, idempotencyKey, requestHash,
            sourceAccountId, null, amount, utcNow);
    }

    public static Transaction CreateTransfer(
        string referenceNo, string idempotencyKey, string requestHash,
        long sourceAccountId, long targetAccountId, decimal amount, DateTime utcNow)
    {
        if (sourceAccountId == targetAccountId)
        {
            throw new DomainException(DomainErrorCodes.SameAccountTransfer);
        }

        return Create(TransactionType.Transfer, referenceNo, idempotencyKey, requestHash,
            sourceAccountId, targetAccountId, amount, utcNow);
    }

    public void MarkSucceeded(DateTime utcNow)
    {
        EnsurePending();
        Status = TransactionStatus.Succeeded;
        CompletedAt = utcNow;
    }

    public void MarkFailed(string failureCode, DateTime utcNow)
    {
        EnsurePending();

        if (string.IsNullOrWhiteSpace(failureCode))
        {
            throw new DomainException(DomainErrorCodes.FailureCodeRequired);
        }

        Status = TransactionStatus.Failed;
        FailureCode = failureCode;
        CompletedAt = utcNow;
    }

    private static Transaction Create(
        TransactionType type, string referenceNo, string idempotencyKey, string requestHash,
        long? sourceAccountId, long? targetAccountId, decimal amount, DateTime utcNow)
    {
        MoneyRules.EnsureWithinTransactionLimit(amount);

        return new Transaction
        {
            ReferenceNo = referenceNo,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            Type = type,
            Status = TransactionStatus.Pending,
            Amount = amount,
            SourceAccountId = sourceAccountId,
            TargetAccountId = targetAccountId,
            CreatedAt = utcNow
        };
    }

    private void EnsurePending()
    {
        if (Status != TransactionStatus.Pending)
        {
            throw new DomainException(DomainErrorCodes.TransactionAlreadyCompleted);
        }
    }
}
