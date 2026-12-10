namespace FinancialTransactionSystem.Application.Reports;

public sealed record ReportPeriodResponse(
    DateOnly PeriodStart,
    long DepositCount,
    decimal DepositAmount,
    long WithdrawCount,
    decimal WithdrawAmount,
    long TransferCount,
    decimal TransferAmount);
