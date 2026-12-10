using FinancialTransactionSystem.Application.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Common;

public static class DateRangeRules
{
    public static IRuleBuilderOptions<T, DateTime?> ValidRangeEnd<T>(
        this IRuleBuilder<T, DateTime?> rule, Func<T, DateTime?> from)
    {
        return rule
            .Must((query, to) => !(to <= from(query))).WithErrorCode(ErrorCodes.OutOfRange);
    }
}
