using System.Linq.Expressions;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private static readonly Expression<Func<Customer, CustomerResponse>> ToResponse = customer =>
        new CustomerResponse(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.CreatedAt,
            customer.UpdatedAt);

    private readonly AppDbContext _dbContext;

    public CustomerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Customer customer)
    {
        _dbContext.Customers.Add(customer);
    }

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Customers.AnyAsync(c => c.Id == id, cancellationToken);
    }

    public Task<Customer?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task<CustomerResponse?> GetResponseByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<CustomerResponse>> GetPageAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var skip = checked((page - 1) * pageSize);

        var totalCount = await _dbContext.Customers.LongCountAsync(cancellationToken);

        var items = await _dbContext.Customers
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerResponse>(items, page, pageSize, totalCount);
    }

    public Task<bool> EmailExistsAsync(
        string normalizedEmail, long? exceptCustomerId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Customers.Where(c => c.Email == normalizedEmail);

        if (exceptCustomerId.HasValue)
        {
            var exceptId = exceptCustomerId.Value;
            query = query.Where(c => c.Id != exceptId);
        }

        return query.AnyAsync(cancellationToken);
    }
}
