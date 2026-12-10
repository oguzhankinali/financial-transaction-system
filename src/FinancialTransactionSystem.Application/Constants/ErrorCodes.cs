namespace FinancialTransactionSystem.Application.Constants;

public static class ErrorCodes
{
    public const string ValidationFailed = "ValidationFailed";
    public const string CustomerNotFound = "CustomerNotFound";
    public const string DuplicateEmail = "DuplicateEmail";
    public const string AccountNotFound = "AccountNotFound";
    public const string TransactionNotFound = "TransactionNotFound";
    public const string ConcurrencyConflict = "ConcurrencyConflict";
    public const string IdempotencyKeyConflict = "IdempotencyKeyConflict";
    public const string InvalidCredentials = "InvalidCredentials";
    public const string Unauthorized = "Unauthorized";
    public const string Forbidden = "Forbidden";
    public const string TooManyRequests = "TooManyRequests";
    public const string Unexpected = "Unexpected";

    public const string Required = "Required";
    public const string MaxLength = "MaxLength";
    public const string InvalidEmail = "InvalidEmail";
    public const string OutOfRange = "OutOfRange";
    public const string InvalidValue = "InvalidValue";
    public const string TooManyDecimalPlaces = "TooManyDecimalPlaces";
}
