using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace FinancialTransactionSystem.Application.Accounts;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _accounts;
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAccountNumberGenerator _accountNumbers;
    private readonly IValidator<UpdateAccountStatusRequest> _statusValidator;
    private readonly IValidator<PagedQuery> _queryValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        IAccountRepository accounts,
        ICustomerRepository customers,
        IUnitOfWork unitOfWork,
        IAccountNumberGenerator accountNumbers,
        IValidator<UpdateAccountStatusRequest> statusValidator,
        IValidator<PagedQuery> queryValidator,
        TimeProvider timeProvider,
        ILogger<AccountService> logger)
    {
        _accounts = accounts;
        _customers = customers;
        _unitOfWork = unitOfWork;
        _accountNumbers = accountNumbers;
        _statusValidator = statusValidator;
        _queryValidator = queryValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<AccountResponse>> CreateAsync(long customerId, CancellationToken cancellationToken)
    {
        if (!await _customers.ExistsAsync(customerId, cancellationToken))
        {
            return Result<AccountResponse>.Failure(CustomerErrors.NotFound);
        }

        for (var attempt = 1; ; attempt++)
        {
            var account = Account.Create(customerId, _accountNumbers.Generate(), _timeProvider.GetUtcDateTime());
            _accounts.Add(account);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return Result<AccountResponse>.Success(AccountResponse.From(account));
            }
            catch (UniqueConstraintViolationException exception)
                when (exception.ConstraintName == ConstraintNames.AccountNumber
                    && attempt < AccountNumberConstants.MaxGenerationAttempts)
            {
                _accounts.Discard(account);
            }
        }
    }

    public async Task<Result<AccountResponse>> GetAsync(long id, CancellationToken cancellationToken)
    {
        var account = await _accounts.GetResponseByIdAsync(id, cancellationToken);

        return account is null
            ? Result<AccountResponse>.Failure(AccountErrors.NotFound)
            : Result<AccountResponse>.Success(account);
    }

    public async Task<Result<PagedResult<AccountResponse>>> ListByCustomerAsync(
        long customerId, PagedQuery query, CancellationToken cancellationToken)
    {
        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<AccountResponse>>.Failure(Error.Validation(validation));
        }

        if (!await _customers.ExistsAsync(customerId, cancellationToken))
        {
            return Result<PagedResult<AccountResponse>>.Failure(CustomerErrors.NotFound);
        }

        var page = await _accounts.GetPageByCustomerAsync(customerId, query.Page, query.PageSize, cancellationToken);
        return Result<PagedResult<AccountResponse>>.Success(page);
    }

    public async Task<Result<AccountResponse>> UpdateStatusAsync(
        long id, UpdateAccountStatusRequest request, CancellationToken cancellationToken)
    {
        var validation = await _statusValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AccountResponse>.Failure(Error.Validation(validation));
        }

        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var account = await _accounts.GetByIdForUpdateAsync(id, cancellationToken);
            if (account is null)
            {
                await _unitOfWork.RollbackAsync();
                return Result<AccountResponse>.Failure(AccountErrors.NotFound);
            }

            if (request.IsActive!.Value)
            {
                account.Activate();
            }
            else
            {
                account.Deactivate();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            return Result<AccountResponse>.Success(AccountResponse.From(account));
        }
        catch (ConcurrencyConflictException)
        {
            await _unitOfWork.RollbackAsync();
            _logger.LogWarning("Status change on account {AccountId} could not acquire the account lock", id);
            return Result<AccountResponse>.Failure(AccountErrors.ConcurrencyConflict);
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }
}
