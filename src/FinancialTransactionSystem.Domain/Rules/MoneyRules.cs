using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Exceptions;

namespace FinancialTransactionSystem.Domain.Rules;

public static class MoneyRules
{
    public static bool HasValidScale(decimal amount)
    {
        return decimal.Round(amount, MoneyConstants.Scale) == amount;
    }

    public static void EnsureValidAmount(decimal amount)
    {
        if (amount <= 0 || !HasValidScale(amount))
        {
            throw new DomainException(DomainErrorCodes.InvalidAmount);
        }
    }

    public static void EnsureWithinTransactionLimit(decimal amount)
    {
        EnsureValidAmount(amount);

        if (amount > MoneyConstants.MaxTransactionAmount)
        {
            throw new DomainException(DomainErrorCodes.AmountExceedsLimit);
        }
    }
}
