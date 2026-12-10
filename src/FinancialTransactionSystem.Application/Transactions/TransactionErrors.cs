using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Transactions;

public static class TransactionErrors
{
    public static readonly Error NotFound = Error.NotFound(ErrorCodes.TransactionNotFound);

    public static readonly Error IdempotencyKeyConflict = Error.Conflict(ErrorCodes.IdempotencyKeyConflict);

    public static Error Rejected(Transaction transaction)
    {
        return Error.BusinessRule(
            transaction.FailureCode!,
            new TransactionReference(transaction.Id, transaction.ReferenceNo));
    }
}
