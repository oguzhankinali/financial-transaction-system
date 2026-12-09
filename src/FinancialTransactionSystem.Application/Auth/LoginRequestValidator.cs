using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.UserName)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.UserName).WithErrorCode(ErrorCodes.MaxLength);

        RuleFor(request => request.Password)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(AuthConstants.MaxPasswordLength).WithErrorCode(ErrorCodes.MaxLength);
    }
}
