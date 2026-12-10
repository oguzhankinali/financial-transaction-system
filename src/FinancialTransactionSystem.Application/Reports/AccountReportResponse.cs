namespace FinancialTransactionSystem.Application.Reports;

public sealed record AccountReportResponse(
    long AccountId,
    DateTime? From,
    DateTime? To,
    long DepositCount,
    decimal DepositAmount,
    long WithdrawCount,
    decimal WithdrawAmount,
    long IncomingTransferCount,
    decimal IncomingTransferAmount,
    long OutgoingTransferCount,
    decimal OutgoingTransferAmount,
    decimal TotalIn,
    decimal TotalOut,
    decimal NetChange);
