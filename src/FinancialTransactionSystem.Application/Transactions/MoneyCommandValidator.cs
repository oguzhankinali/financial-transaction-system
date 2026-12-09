using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Rules;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public class MoneyCommandValidator : AbstractValidator<MoneyCommand>
{
    public MoneyCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(command => command.Amount)
            .NotNull().WithErrorCode(ErrorCodes.Required)
            .GreaterThan(0m).WithErrorCode(ErrorCodes.OutOfRange)
            .LessThanOrEqualTo(MoneyConstants.MaxTransactionAmount).WithErrorCode(ErrorCodes.OutOfRange)
            .Must(amount => MoneyRules.HasValidScale(amount!.Value)).WithErrorCode(ErrorCodes.TooManyDecimalPlaces);

        RuleFor(command => command.IdempotencyKey)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.IdempotencyKey).WithErrorCode(ErrorCodes.MaxLength);
    }
}
