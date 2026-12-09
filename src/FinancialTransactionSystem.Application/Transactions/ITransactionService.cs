using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Transactions;

public interface ITransactionService
{
    Task<Result<TransactionResponse>> DepositAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken);

    Task<Result<TransactionResponse>> WithdrawAsync(
        long accountId, MoneyCommand command, CancellationToken cancellationToken);

    Task<Result<TransactionResponse>> TransferAsync(TransferCommand command, CancellationToken cancellationToken);
}
