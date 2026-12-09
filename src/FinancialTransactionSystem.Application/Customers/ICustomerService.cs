using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Customers;

public interface ICustomerService
{
    Task<Result<CustomerResponse>> CreateAsync(SaveCustomerRequest request, CancellationToken cancellationToken);

    Task<Result<CustomerResponse>> UpdateAsync(long id, SaveCustomerRequest request, CancellationToken cancellationToken);

    Task<Result<CustomerResponse>> GetAsync(long id, CancellationToken cancellationToken);

    Task<Result<PagedResult<CustomerResponse>>> ListAsync(PagedQuery query, CancellationToken cancellationToken);
}
