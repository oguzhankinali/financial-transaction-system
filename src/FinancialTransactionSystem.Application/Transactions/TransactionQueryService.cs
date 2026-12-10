using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Transactions;

public class TransactionQueryService : ITransactionQueryService
{
    private readonly IAccountRepository _accounts;
    private readonly ITransactionRepository _transactions;
    private readonly IValidator<TransactionHistoryQuery> _queryValidator;

    public TransactionQueryService(
        IAccountRepository accounts,
        ITransactionRepository transactions,
        IValidator<TransactionHistoryQuery> queryValidator)
    {
        _accounts = accounts;
        _transactions = transactions;
        _queryValidator = queryValidator;
    }

    public async Task<Result<TransactionResponse>> GetAsync(long id, CancellationToken cancellationToken)
    {
        var transaction = await _transactions.GetResponseByIdAsync(id, cancellationToken);

        return transaction is null
            ? Result<TransactionResponse>.Failure(TransactionErrors.NotFound)
            : Result<TransactionResponse>.Success(transaction);
    }

    public async Task<Result<PagedResult<TransactionResponse>>> ListByAccountAsync(
        long accountId, TransactionHistoryQuery query, CancellationToken cancellationToken)
    {
        var utcQuery = query with { From = query.From.AsUtc(), To = query.To.AsUtc() };

        var validation = await _queryValidator.ValidateAsync(utcQuery, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<TransactionResponse>>.Failure(Error.Validation(validation));
        }

        if (!await _accounts.ExistsAsync(accountId, cancellationToken))
        {
            return Result<PagedResult<TransactionResponse>>.Failure(AccountErrors.NotFound);
        }

        var page = await _transactions.GetPageByAccountAsync(accountId, utcQuery, cancellationToken);
        return Result<PagedResult<TransactionResponse>>.Success(page);
    }
}
