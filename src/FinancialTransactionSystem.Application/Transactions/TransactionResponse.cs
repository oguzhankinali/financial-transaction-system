using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Transactions;

public sealed record TransactionResponse(
    long Id,
    string ReferenceNo,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    long? SourceAccountId,
    long? TargetAccountId,
    string? FailureCode,
    DateTime CreatedAt,
    DateTime? CompletedAt)
{
    public static TransactionResponse From(Transaction transaction)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.ReferenceNo,
            transaction.Type,
            transaction.Status,
            transaction.Amount,
            transaction.SourceAccountId,
            transaction.TargetAccountId,
            transaction.FailureCode,
            transaction.CreatedAt,
            transaction.CompletedAt);
    }
}
