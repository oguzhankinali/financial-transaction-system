namespace FinancialTransactionSystem.Application.Reports;

public sealed record ReportSummaryQuery(
    DateTime? From = null,
    DateTime? To = null,
    ReportPeriod Period = ReportPeriod.Day);
