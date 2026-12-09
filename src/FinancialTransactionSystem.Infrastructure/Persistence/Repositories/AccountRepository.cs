using System.Linq.Expressions;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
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

    public Task<Account?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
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
