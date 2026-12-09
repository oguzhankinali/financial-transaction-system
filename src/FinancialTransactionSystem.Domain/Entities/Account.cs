using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Exceptions;
using FinancialTransactionSystem.Domain.Rules;

namespace FinancialTransactionSystem.Domain.Entities;

public class Account
{
    private Account()
    {
    }

    public long Id { get; private set; }
    public long CustomerId { get; private set; }
    public string AccountNumber { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static Account Create(long customerId, string accountNumber, DateTime utcNow)
    {
        return new Account
        {
            CustomerId = customerId,
            AccountNumber = accountNumber,
            Balance = 0m,
            IsActive = true,
            CreatedAt = utcNow
        };
    }

    public void Credit(decimal amount)
    {
        EnsureCanCredit(amount);
        Balance += amount;
    }

    public void Debit(decimal amount)
    {
        EnsureCanDebit(amount);
        Balance -= amount;
    }

    public void EnsureCanCredit(decimal amount)
    {
        EnsureActive();
        MoneyRules.EnsureValidAmount(amount);

        if (amount > MoneyConstants.MaxBalance - Balance)
        {
            throw new DomainException(DomainErrorCodes.BalanceLimitExceeded);
        }
    }

    public void EnsureCanDebit(decimal amount)
    {
        EnsureActive();
        MoneyRules.EnsureValidAmount(amount);

        if (amount > Balance)
        {
            throw new DomainException(DomainErrorCodes.InsufficientBalance);
        }
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new DomainException(DomainErrorCodes.AccountInactive);
        }
    }
}
