using FinancialTransactionSystem.Application.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Accounts;

public class UpdateAccountStatusRequestValidator : AbstractValidator<UpdateAccountStatusRequest>
{
    public UpdateAccountStatusRequestValidator()
    {
        RuleFor(request => request.IsActive)
            .NotNull().WithErrorCode(ErrorCodes.Required);
    }
}
