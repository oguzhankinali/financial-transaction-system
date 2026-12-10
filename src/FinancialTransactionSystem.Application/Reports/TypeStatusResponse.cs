using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Reports;

public sealed record TypeStatusResponse(TransactionType Type, long SucceededCount, long FailedCount);
