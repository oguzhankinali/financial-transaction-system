using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Reports;

public sealed record AccountFlowRow(TransactionType Type, bool IsIncoming, long Count, decimal Amount);
