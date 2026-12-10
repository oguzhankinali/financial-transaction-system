using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Accounts.Fakes;

public class FakeAccountRepository : IAccountRepository
{
    private long _nextId = 1;

    public List<Account> Accounts { get; } = new();

    public Exception? LockException { get; set; }

    public List<long> LockedIds { get; } = new();

    public void Add(Account account)
    {
        typeof(Account).GetProperty(nameof(Account.Id))!.SetValue(account, _nextId++);
        Accounts.Add(account);
    }

    public void Discard(Account account)
    {
        Accounts.Remove(account);
    }

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Accounts.Any(a => a.Id == id));
    }

    public Task<Account?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken)
    {
        if (LockException is not null)
        {
            throw LockException;
        }

        LockedIds.Add(id);
        return Task.FromResult(Accounts.FirstOrDefault(a => a.Id == id));
    }

    public Task<AccountResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        var account = Accounts.FirstOrDefault(a => a.Id == id);
        return Task.FromResult(account is null ? null : AccountResponse.From(account));
    }

    public Task<PagedResult<AccountResponse>> GetPageByCustomerAsync(
        long customerId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var owned = Accounts.Where(a => a.CustomerId == customerId).OrderBy(a => a.Id).ToList();
        var items = owned.Skip((page - 1) * pageSize).Take(pageSize).Select(AccountResponse.From).ToList();

        return Task.FromResult(new PagedResult<AccountResponse>(items, page, pageSize, owned.Count));
    }
}
