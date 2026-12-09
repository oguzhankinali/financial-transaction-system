using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Transactions.Fakes;

public class FakeTransactionRepository : ITransactionRepository
{
    private long _nextId = 1;

    public List<Transaction> Transactions { get; } = new();

    public void Add(Transaction transaction)
    {
        typeof(Transaction).GetProperty(nameof(Transaction.Id))!.SetValue(transaction, _nextId++);
        Transactions.Add(transaction);
    }

    public Task<Transaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        return Task.FromResult(Transactions.FirstOrDefault(t => t.IdempotencyKey == idempotencyKey));
    }
}
