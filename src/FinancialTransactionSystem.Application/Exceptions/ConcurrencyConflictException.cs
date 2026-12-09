namespace FinancialTransactionSystem.Application.Exceptions;

public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(Exception innerException)
        : base("The row lock could not be acquired.", innerException)
    {
    }
}
