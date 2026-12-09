using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Rules;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public static class TransactionRules
{
    public static IRuleBuilderOptions<T, decimal?> ValidTransactionAmount<T>(this IRuleBuilder<T, decimal?> rule)
    {
        return rule
            .NotNull().WithErrorCode(ErrorCodes.Required)
            .GreaterThan(0m).WithErrorCode(ErrorCodes.OutOfRange)
            .LessThanOrEqualTo(MoneyConstants.MaxTransactionAmount).WithErrorCode(ErrorCodes.OutOfRange)
            .Must(amount => MoneyRules.HasValidScale(amount!.Value)).WithErrorCode(ErrorCodes.TooManyDecimalPlaces);
    }

    public static IRuleBuilderOptions<T, string?> ValidIdempotencyKey<T>(this IRuleBuilder<T, string?> rule)
    {
        return rule
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.IdempotencyKey).WithErrorCode(ErrorCodes.MaxLength);
    }
}
