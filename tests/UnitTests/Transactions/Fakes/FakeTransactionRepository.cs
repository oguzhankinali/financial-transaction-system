using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Transactions.Fakes;

public class FakeTransactionRepository : ITransactionRepository
{
    private long _nextId = 1;

    public List<Transaction> Transactions { get; } = new();

    public TransactionHistoryQuery? PageQuery { get; private set; }

    public void Add(Transaction transaction)
    {
        typeof(Transaction).GetProperty(nameof(Transaction.Id))!.SetValue(transaction, _nextId++);
        Transactions.Add(transaction);
    }

    public Task<Transaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        return Task.FromResult(Transactions.FirstOrDefault(t => t.IdempotencyKey == idempotencyKey));
    }

    public Task<TransactionResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        var transaction = Transactions.FirstOrDefault(t => t.Id == id);
        return Task.FromResult(transaction is null ? null : TransactionResponse.From(transaction));
    }

    // Filtering and sorting run in the database and are covered by the integration tests.
    public Task<PagedResult<TransactionResponse>> GetPageByAccountAsync(
        long accountId, TransactionHistoryQuery query, CancellationToken cancellationToken)
    {
        PageQuery = query;
        return Task.FromResult(new PagedResult<TransactionResponse>([], query.Page, query.PageSize, 0));
    }
}
