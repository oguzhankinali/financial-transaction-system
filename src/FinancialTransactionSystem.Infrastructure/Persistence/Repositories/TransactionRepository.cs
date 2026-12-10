using System.Linq.Expressions;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private static readonly Expression<Func<Transaction, TransactionResponse>> ToResponse = transaction =>
        new TransactionResponse(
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

    private readonly AppDbContext _dbContext;

    public TransactionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Transaction transaction)
    {
        _dbContext.Transactions.Add(transaction);
    }

    public Task<Transaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public Task<TransactionResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<TransactionResponse>> GetPageByAccountAsync(
        long accountId, TransactionHistoryQuery query, CancellationToken cancellationToken)
    {
        var skip = checked((query.Page - 1) * query.PageSize);

        var branches = AccountBranches(accountId, query);

        var totalCount = await branches.Aggregate(Queryable.Concat).LongCountAsync(cancellationToken);
        if (skip >= totalCount)
        {
            return new PagedResult<TransactionResponse>([], query.Page, query.PageSize, totalCount);
        }

        // By date, each account index delivers its branch already ordered, so a branch can stop at the end
        // of the requested page. No index orders by amount, where one OR query measured faster.
        var pageEnd = (int)Math.Min((long)skip + query.PageSize, int.MaxValue);
        var candidates = query.SortBy == TransactionSortField.Amount
            ? Filter(
                _dbContext.Transactions.Where(
                    t => t.SourceAccountId == accountId || t.TargetAccountId == accountId),
                query)
            : branches
                .Select(branch => Sort(branch, query.SortBy, query.SortDir).Take(pageEnd))
                .Aggregate(Queryable.Concat);

        var items = await Sort(candidates, query.SortBy, query.SortDir)
            .Skip(skip)
            .Take(query.PageSize)
            .AsNoTracking()
            .Select(ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResult<TransactionResponse>(items, query.Page, query.PageSize, totalCount);
    }

    // Outgoing and incoming rows are queried separately so that PostgreSQL can use one account index for each.
    // They never overlap, because source and target differ. A deposit has no source and a withdrawal has no
    // target, and searching the impossible side could scan the whole table.
    private List<IQueryable<Transaction>> AccountBranches(long accountId, TransactionHistoryQuery query)
    {
        var branches = new List<IQueryable<Transaction>>();

        if (query.Type != TransactionType.Deposit)
        {
            branches.Add(Filter(_dbContext.Transactions.Where(t => t.SourceAccountId == accountId), query));
        }

        if (query.Type != TransactionType.Withdraw)
        {
            branches.Add(Filter(_dbContext.Transactions.Where(t => t.TargetAccountId == accountId), query));
        }

        return branches;
    }

    private static IQueryable<Transaction> Filter(
        IQueryable<Transaction> transactions, TransactionHistoryQuery query)
    {
        if (query.From is { } from)
        {
            transactions = transactions.Where(t => t.CreatedAt >= from);
        }

        if (query.To is { } to)
        {
            transactions = transactions.Where(t => t.CreatedAt < to);
        }

        if (query.Type is { } type)
        {
            transactions = transactions.Where(t => t.Type == type);
        }

        if (query.MinAmount is { } minAmount)
        {
            transactions = transactions.Where(t => t.Amount >= minAmount);
        }

        if (query.MaxAmount is { } maxAmount)
        {
            transactions = transactions.Where(t => t.Amount <= maxAmount);
        }

        return transactions;
    }

    private static IQueryable<Transaction> Sort(
        IQueryable<Transaction> transactions, TransactionSortField sortBy, SortDirection direction)
    {
        return (sortBy, direction) switch
        {
            (TransactionSortField.Amount, SortDirection.Asc) =>
                transactions.OrderBy(t => t.Amount).ThenBy(t => t.Id),
            (TransactionSortField.Amount, SortDirection.Desc) =>
                transactions.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Id),
            (_, SortDirection.Asc) =>
                transactions.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
            _ =>
                transactions.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };
    }
}
