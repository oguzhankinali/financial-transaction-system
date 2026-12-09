using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Customers;

public class SaveCustomerRequestValidator : AbstractValidator<SaveCustomerRequest>
{
    public SaveCustomerRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.FirstName)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.Name).WithErrorCode(ErrorCodes.MaxLength);

        RuleFor(request => request.LastName)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.Name).WithErrorCode(ErrorCodes.MaxLength);

        RuleFor(request => request.Email)
            .NotEmpty().WithErrorCode(ErrorCodes.Required)
            .MaximumLength(FieldLengths.Email).WithErrorCode(ErrorCodes.MaxLength)
            .EmailAddress().WithErrorCode(ErrorCodes.InvalidEmail);
    }
}
