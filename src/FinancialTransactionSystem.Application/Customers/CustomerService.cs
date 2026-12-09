using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Customers;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<SaveCustomerRequest> _requestValidator;
    private readonly IValidator<PagedQuery> _queryValidator;
    private readonly TimeProvider _timeProvider;

    public CustomerService(
        ICustomerRepository customers,
        IUnitOfWork unitOfWork,
        IValidator<SaveCustomerRequest> requestValidator,
        IValidator<PagedQuery> queryValidator,
        TimeProvider timeProvider)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
        _requestValidator = requestValidator;
        _queryValidator = queryValidator;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CustomerResponse>> CreateAsync(
        SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var validation = await _requestValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<CustomerResponse>.Failure(Error.Validation(validation));
        }

        var email = Customer.NormalizeEmail(request.Email);
        if (await _customers.EmailExistsAsync(email, null, cancellationToken))
        {
            return Result<CustomerResponse>.Failure(CustomerErrors.DuplicateEmail);
        }

        var customer = Customer.Create(request.FirstName, request.LastName, request.Email, UtcNow());
        _customers.Add(customer);

        var saveError = await TrySaveAsync(cancellationToken);
        return saveError is null
            ? Result<CustomerResponse>.Success(CustomerResponse.From(customer))
            : Result<CustomerResponse>.Failure(saveError);
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(
        long id, SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var validation = await _requestValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<CustomerResponse>.Failure(Error.Validation(validation));
        }

        var customer = await _customers.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return Result<CustomerResponse>.Failure(CustomerErrors.NotFound);
        }

        var email = Customer.NormalizeEmail(request.Email);
        if (await _customers.EmailExistsAsync(email, id, cancellationToken))
        {
            return Result<CustomerResponse>.Failure(CustomerErrors.DuplicateEmail);
        }

        customer.Update(request.FirstName, request.LastName, request.Email, UtcNow());

        var saveError = await TrySaveAsync(cancellationToken);
        return saveError is null
            ? Result<CustomerResponse>.Success(CustomerResponse.From(customer))
            : Result<CustomerResponse>.Failure(saveError);
    }

    public async Task<Result<CustomerResponse>> GetAsync(long id, CancellationToken cancellationToken)
    {
        var customer = await _customers.GetResponseByIdAsync(id, cancellationToken);

        return customer is null
            ? Result<CustomerResponse>.Failure(CustomerErrors.NotFound)
            : Result<CustomerResponse>.Success(customer);
    }

    public async Task<Result<PagedResult<CustomerResponse>>> ListAsync(
        PagedQuery query, CancellationToken cancellationToken)
    {
        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<CustomerResponse>>.Failure(Error.Validation(validation));
        }

        var page = await _customers.GetPageAsync(query.Page, query.PageSize, cancellationToken);
        return Result<PagedResult<CustomerResponse>>.Success(page);
    }

    private async Task<Error?> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (UniqueConstraintViolationException exception)
            when (exception.ConstraintName == ConstraintNames.CustomerEmail)
        {
            return CustomerErrors.DuplicateEmail;
        }
    }

    private DateTime UtcNow() => _timeProvider.GetUtcDateTime();
}
