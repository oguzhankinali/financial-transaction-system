using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Customers;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public class ThrowingCustomerService : ICustomerService
{
    public const string SecretMessage = "secret-internal-detail";

    public Task<Result<CustomerResponse>> CreateAsync(SaveCustomerRequest request, CancellationToken cancellationToken)
        => throw new InvalidOperationException(SecretMessage);

    public Task<Result<CustomerResponse>> UpdateAsync(long id, SaveCustomerRequest request, CancellationToken cancellationToken)
        => throw new InvalidOperationException(SecretMessage);

    public Task<Result<CustomerResponse>> GetAsync(long id, CancellationToken cancellationToken)
        => throw new InvalidOperationException(SecretMessage);

    public Task<Result<PagedResult<CustomerResponse>>> ListAsync(PagedQuery query, CancellationToken cancellationToken)
        => throw new InvalidOperationException(SecretMessage);
}
