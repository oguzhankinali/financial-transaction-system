using FinancialTransactionSystem.Application.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Common;

public static class PagingRules
{
    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule)
    {
        return rule
            .InclusiveBetween(1, PagingConstants.MaxPageSize).WithErrorCode(ErrorCodes.OutOfRange);
    }

    public static IRuleBuilderOptions<T, int> ValidPage<T>(this IRuleBuilder<T, int> rule, Func<T, int> pageSize)
    {
        return rule
            .GreaterThanOrEqualTo(1).WithErrorCode(ErrorCodes.OutOfRange)
            .Must((query, page) => (long)(page - 1) * pageSize(query) <= int.MaxValue)
            .WithErrorCode(ErrorCodes.OutOfRange);
    }
}
