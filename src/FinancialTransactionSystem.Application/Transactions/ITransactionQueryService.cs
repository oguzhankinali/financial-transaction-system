using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Transactions;

public interface ITransactionQueryService
{
    Task<Result<TransactionResponse>> GetAsync(long id, CancellationToken cancellationToken);

    Task<Result<PagedResult<TransactionResponse>>> ListByAccountAsync(
        long accountId, TransactionHistoryQuery query, CancellationToken cancellationToken);
}
