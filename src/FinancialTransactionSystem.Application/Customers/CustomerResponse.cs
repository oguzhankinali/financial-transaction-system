using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Customers;

public sealed record CustomerResponse(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static CustomerResponse From(Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.CreatedAt,
            customer.UpdatedAt);
    }
}
