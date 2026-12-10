namespace FinancialTransactionSystem.Application.Reports;

public sealed record ReportRangeQuery(DateTime? From = null, DateTime? To = null);
