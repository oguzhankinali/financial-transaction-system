using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.Application.Accounts;

public static class AccountErrors
{
    public static readonly Error NotFound = Error.NotFound(ErrorCodes.AccountNotFound);

    public static readonly Error ConcurrencyConflict = Error.Conflict(ErrorCodes.ConcurrencyConflict);
}
