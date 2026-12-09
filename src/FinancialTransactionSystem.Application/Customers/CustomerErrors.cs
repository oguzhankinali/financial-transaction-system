using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.Application.Customers;

public static class CustomerErrors
{
    public static readonly Error NotFound = Error.NotFound(ErrorCodes.CustomerNotFound);

    public static readonly Error DuplicateEmail = Error.Conflict(ErrorCodes.DuplicateEmail);
}
