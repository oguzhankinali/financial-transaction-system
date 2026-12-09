using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.Application.Auth;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(ErrorCodes.InvalidCredentials);
}
