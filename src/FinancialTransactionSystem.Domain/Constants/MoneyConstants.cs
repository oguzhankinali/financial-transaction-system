namespace FinancialTransactionSystem.Domain.Constants;

public static class MoneyConstants
{
    public const int Precision = 18;
    public const int Scale = 2;
    public const decimal MaxTransactionAmount = 1_000_000.00m;
    public const decimal MaxBalance = 9_999_999_999_999_999.99m;
}
