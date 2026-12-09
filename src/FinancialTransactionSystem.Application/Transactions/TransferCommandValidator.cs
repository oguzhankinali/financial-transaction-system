using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public class TransferCommandValidator : AbstractValidator<TransferCommand>
{
    public TransferCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(command => command.SourceAccountId)
            .NotNull().WithErrorCode(ErrorCodes.Required);

        RuleFor(command => command.TargetAccountId)
            .NotNull().WithErrorCode(ErrorCodes.Required)
            .NotEqual(command => command.SourceAccountId).WithErrorCode(DomainErrorCodes.SameAccountTransfer);

        RuleFor(command => command.Amount).ValidTransactionAmount();
        RuleFor(command => command.IdempotencyKey).ValidIdempotencyKey();
    }
}
