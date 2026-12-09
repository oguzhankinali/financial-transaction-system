using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<Transaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
}
