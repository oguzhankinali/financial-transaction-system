namespace FinancialTransactionSystem.Application.Reports;

public sealed record ReportSummaryResponse(
    DateTime From,
    DateTime To,
    ReportPeriod Period,
    decimal TotalInflow,
    decimal TotalOutflow,
    decimal NetFlow,
    IReadOnlyList<ReportPeriodResponse> Periods);
