using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Reports;

public sealed record PeriodTotalRow(DateOnly PeriodStart, TransactionType Type, long Count, decimal Amount);
