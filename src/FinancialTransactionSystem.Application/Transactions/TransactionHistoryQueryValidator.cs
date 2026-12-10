using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Rules;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public class TransactionHistoryQueryValidator : AbstractValidator<TransactionHistoryQuery>
{
    public TransactionHistoryQueryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(query => query.PageSize).ValidPageSize();
        RuleFor(query => query.Page).ValidPage((TransactionHistoryQuery query) => query.PageSize);

        RuleFor(query => query.Type).IsInEnum().WithErrorCode(ErrorCodes.InvalidValue);
        RuleFor(query => query.SortBy).IsInEnum().WithErrorCode(ErrorCodes.InvalidValue);
        RuleFor(query => query.SortDir).IsInEnum().WithErrorCode(ErrorCodes.InvalidValue);

        RuleFor(query => query.To)
            .Must((query, to) => !(to <= query.From)).WithErrorCode(ErrorCodes.OutOfRange);

        RuleFor(query => query.MinAmount)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.OutOfRange)
            .Must(HasValidScale).WithErrorCode(ErrorCodes.TooManyDecimalPlaces);

        RuleFor(query => query.MaxAmount)
            .GreaterThanOrEqualTo(0m).WithErrorCode(ErrorCodes.OutOfRange)
            .Must(HasValidScale).WithErrorCode(ErrorCodes.TooManyDecimalPlaces)
            .Must((query, maxAmount) => !(maxAmount < query.MinAmount)).WithErrorCode(ErrorCodes.OutOfRange);
    }

    private static bool HasValidScale(decimal? amount)
    {
        return amount is null || MoneyRules.HasValidScale(amount.Value);
    }
}
