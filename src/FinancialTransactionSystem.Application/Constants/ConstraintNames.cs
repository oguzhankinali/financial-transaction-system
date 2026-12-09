namespace FinancialTransactionSystem.Application.Constants;

public static class ConstraintNames
{
    public const string CustomerEmail = "IX_Customers_Email";
    public const string AccountNumber = "IX_Accounts_AccountNumber";
    public const string TransactionIdempotencyKey = "IX_Transactions_IdempotencyKey";
}
