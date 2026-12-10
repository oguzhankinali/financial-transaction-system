using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<Transaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    Task<TransactionResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken);

    Task<PagedResult<TransactionResponse>> GetPageByAccountAsync(
        long accountId, TransactionHistoryQuery query, CancellationToken cancellationToken);
}
