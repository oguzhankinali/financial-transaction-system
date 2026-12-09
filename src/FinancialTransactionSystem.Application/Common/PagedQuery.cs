using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.Application.Common;

public sealed record PagedQuery(
    int Page = PagingConstants.DefaultPage,
    int PageSize = PagingConstants.DefaultPageSize);
