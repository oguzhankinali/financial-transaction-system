namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record ReportPeriodBody(
    DateOnly PeriodStart,
    long DepositCount,
    decimal DepositAmount,
    long WithdrawCount,
    decimal WithdrawAmount,
    long TransferCount,
    decimal TransferAmount);
