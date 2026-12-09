using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Accounts;

public sealed record AccountResponse(
    long Id,
    long CustomerId,
    string AccountNumber,
    decimal Balance,
    bool IsActive,
    DateTime CreatedAt)
{
    public static AccountResponse From(Account account)
    {
        return new AccountResponse(
            account.Id,
            account.CustomerId,
            account.AccountNumber,
            account.Balance,
            account.IsActive,
            account.CreatedAt);
    }
}
