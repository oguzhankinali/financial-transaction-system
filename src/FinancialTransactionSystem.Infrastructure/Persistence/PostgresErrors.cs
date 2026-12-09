using Npgsql;

namespace FinancialTransactionSystem.Infrastructure.Persistence;

public static class PostgresErrors
{
    public static bool IsLockConflict(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException
                {
                    SqlState: PostgresErrorCodes.LockNotAvailable or PostgresErrorCodes.DeadlockDetected
                })
            {
                return true;
            }
        }

        return false;
    }
}
