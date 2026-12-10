using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Reports;

public sealed record StatusCountRow(TransactionType Type, TransactionStatus Status, string? FailureCode, long Count);
