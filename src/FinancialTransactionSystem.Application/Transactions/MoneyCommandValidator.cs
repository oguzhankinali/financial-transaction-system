using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public class MoneyCommandValidator : AbstractValidator<MoneyCommand>
{
    public MoneyCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(command => command.Amount).ValidTransactionAmount();
        RuleFor(command => command.IdempotencyKey).ValidIdempotencyKey();
    }
}
