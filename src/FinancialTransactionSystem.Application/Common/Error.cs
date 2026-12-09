using FinancialTransactionSystem.Application.Constants;
using FluentValidation.Results;

namespace FinancialTransactionSystem.Application.Common;

public sealed record Error(
    string Code,
    ErrorType Type,
    IReadOnlyList<FieldError>? FieldErrors = null,
    TransactionReference? Transaction = null)
{
    public static Error NotFound(string code) => new(code, ErrorType.NotFound);

    public static Error Conflict(string code) => new(code, ErrorType.Conflict);

    public static Error Unauthorized(string code) => new(code, ErrorType.Unauthorized);

    public static Error BusinessRule(string code, TransactionReference transaction) =>
        new(code, ErrorType.BusinessRule, Transaction: transaction);

    public static Error Validation(ValidationResult validationResult)
    {
        var fieldErrors = validationResult.Errors
            .Select(failure => new FieldError(failure.PropertyName, failure.ErrorCode))
            .ToList();

        return new Error(ErrorCodes.ValidationFailed, ErrorType.Validation, fieldErrors);
    }
}
