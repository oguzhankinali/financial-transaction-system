namespace FinancialTransactionSystem.IntegrationTests.Models;

public sealed record ReportSummaryBody(
    DateTime From,
    DateTime To,
    string Period,
    decimal TotalInflow,
    decimal TotalOutflow,
    decimal NetFlow,
    List<ReportPeriodBody> Periods);
