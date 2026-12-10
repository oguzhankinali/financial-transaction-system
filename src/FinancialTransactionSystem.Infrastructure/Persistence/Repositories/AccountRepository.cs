using System.Linq.Expressions;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Repositories;

public class AccountRepository : IAccountRepository
{
    private static readonly Expression<Func<Account, AccountResponse>> ToResponse = account =>
        new AccountResponse(
            account.Id,
            account.CustomerId,
            account.AccountNumber,
            account.Balance,
            account.IsActive,
            account.CreatedAt);

    private readonly AppDbContext _dbContext;

    public AccountRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Account account)
    {
        _dbContext.Accounts.Add(account);
    }

    public void Discard(Account account)
    {
        _dbContext.Entry(account).State = EntityState.Detached;
    }

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Accounts.AnyAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<Account?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken)
    {
        try
        {
            var accounts = await _dbContext.Accounts
                .FromSql($"SELECT * FROM \"Accounts\" WHERE \"Id\" = {id} FOR UPDATE")
                .ToListAsync(cancellationToken);

            return accounts.SingleOrDefault();
        }
        catch (Exception exception) when (PostgresErrors.IsLockConflict(exception))
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public Task<AccountResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Accounts
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<AccountResponse>> GetPageByCustomerAsync(
        long customerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var skip = checked((page - 1) * pageSize);
        var accounts = _dbContext.Accounts.AsNoTracking().Where(a => a.CustomerId == customerId);

        var totalCount = await accounts.LongCountAsync(cancellationToken);

        var items = await accounts
            .OrderBy(a => a.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResult<AccountResponse>(items, page, pageSize, totalCount);
    }
}
