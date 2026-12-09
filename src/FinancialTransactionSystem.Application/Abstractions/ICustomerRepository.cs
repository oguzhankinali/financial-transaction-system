using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface ICustomerRepository
{
    void Add(Customer customer);

    Task<bool> ExistsAsync(long id, CancellationToken cancellationToken);

    Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken);

    Task<CustomerResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken);

    Task<PagedResult<CustomerResponse>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string normalizedEmail, long? exceptCustomerId, CancellationToken cancellationToken);
}
