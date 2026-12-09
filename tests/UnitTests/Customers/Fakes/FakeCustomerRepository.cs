using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Customers.Fakes;

public class FakeCustomerRepository : ICustomerRepository
{
    private long _nextId = 1;

    public List<Customer> Customers { get; } = new();

    public void Add(Customer customer)
    {
        typeof(Customer).GetProperty(nameof(Customer.Id))!.SetValue(customer, _nextId++);
        Customers.Add(customer);
    }

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Customers.Any(c => c.Id == id));
    }

    public Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Customers.FirstOrDefault(c => c.Id == id));
    }

    public Task<CustomerResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        var customer = Customers.FirstOrDefault(c => c.Id == id);
        return Task.FromResult(customer is null ? null : CustomerResponse.From(customer));
    }

    public Task<PagedResult<CustomerResponse>> GetPageAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var items = Customers
            .OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(CustomerResponse.From)
            .ToList();

        return Task.FromResult(new PagedResult<CustomerResponse>(items, page, pageSize, Customers.Count));
    }

    public Task<bool> EmailExistsAsync(
        string normalizedEmail, long? exceptCustomerId, CancellationToken cancellationToken)
    {
        var exists = Customers.Any(c => c.Email == normalizedEmail && c.Id != exceptCustomerId);
        return Task.FromResult(exists);
    }
}
