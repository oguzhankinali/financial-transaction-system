using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Transactions;

public sealed record TransactionHistoryQuery(
    DateTime? From = null,
    DateTime? To = null,
    TransactionType? Type = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    TransactionSortField SortBy = TransactionSortField.CreatedAt,
    SortDirection SortDir = SortDirection.Desc,
    int Page = PagingConstants.DefaultPage,
    int PageSize = PagingConstants.DefaultPageSize);
