using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Accounts;

public interface IAccountService
{
    Task<Result<AccountResponse>> CreateAsync(long customerId, CancellationToken cancellationToken);

    Task<Result<AccountResponse>> GetAsync(long id, CancellationToken cancellationToken);

    Task<Result<PagedResult<AccountResponse>>> ListByCustomerAsync(
        long customerId, PagedQuery query, CancellationToken cancellationToken);

    Task<Result<AccountResponse>> UpdateStatusAsync(
        long id, UpdateAccountStatusRequest request, CancellationToken cancellationToken);
}
