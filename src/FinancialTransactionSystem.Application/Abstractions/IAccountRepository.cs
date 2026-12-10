using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IAccountRepository
{
    void Add(Account account);

    void Discard(Account account);

    Task<bool> ExistsAsync(long id, CancellationToken cancellationToken);

    Task<Account?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken);

    Task<AccountResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken);

    Task<PagedResult<AccountResponse>> GetPageByCustomerAsync(
        long customerId, int page, int pageSize, CancellationToken cancellationToken);
}
