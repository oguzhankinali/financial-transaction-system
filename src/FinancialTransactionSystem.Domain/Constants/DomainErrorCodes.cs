namespace FinancialTransactionSystem.Domain.Constants;

public static class DomainErrorCodes
{
    public const string InvalidAmount = "InvalidAmount";
    public const string AmountExceedsLimit = "AmountExceedsLimit";
    public const string InsufficientBalance = "InsufficientBalance";
    public const string BalanceLimitExceeded = "BalanceLimitExceeded";
    public const string AccountInactive = "AccountInactive";
    public const string SameAccountTransfer = "SameAccountTransfer";
    public const string InvalidTransactionAccounts = "InvalidTransactionAccounts";
    public const string TransactionAlreadyCompleted = "TransactionAlreadyCompleted";
    public const string FailureCodeRequired = "FailureCodeRequired";
}
