namespace FinancialTransactionSystem.Infrastructure.Persistence.Repositories;

// Raw SQL results do not use the entity's value converters, so the type is read as text.
internal sealed record PeriodTotalSqlRow(DateOnly PeriodStart, string Type, long Count, decimal Amount);
