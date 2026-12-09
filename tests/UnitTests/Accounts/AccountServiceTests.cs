using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.UnitTests.Accounts.Fakes;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinancialTransactionSystem.UnitTests.Accounts;

public class AccountServiceTests
{
    private const long CustomerId = 1;

    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAccountNumberGenerator _accountNumbers = new();
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _customers.Add(Customer.Create("Ayse", "Yilmaz", "ayse@example.com", Now.UtcDateTime));
        _service = new AccountService(
            _accounts,
            _customers,
            _unitOfWork,
            _accountNumbers,
            new UpdateAccountStatusRequestValidator(),
            new PagedQueryValidator(),
            new FixedTimeProvider(Now),
            NullLogger<AccountService>.Instance);
    }

    [Fact]
    public async Task Create_ExistingCustomer_OpensActiveAccountWithZeroBalance()
    {
        var result = await _service.CreateAsync(CustomerId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(CustomerId, result.Value!.CustomerId);
        Assert.Equal(0m, result.Value.Balance);
        Assert.True(result.Value.IsActive);
        Assert.Equal(Now.UtcDateTime, result.Value.CreatedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_UnknownCustomer_ReturnsNotFound_AndSavesNothing()
    {
        var result = await _service.CreateAsync(99, CancellationToken.None);

        Assert.Equal(CustomerErrors.NotFound, result.Error);
        Assert.Empty(_accounts.Accounts);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_NumberCollidesTwice_SucceedsOnThirdAttempt_KeepingOnlyOneAccount()
    {
        _unitOfWork.ViolatedConstraint = ConstraintNames.AccountNumber;
        _unitOfWork.ViolationLimit = 2;

        var result = await _service.CreateAsync(CustomerId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, _accountNumbers.GeneratedCount);
        Assert.Equal(result.Value!.AccountNumber, Assert.Single(_accounts.Accounts).AccountNumber);
    }

    [Fact]
    public async Task Create_NumberAlwaysCollides_ThrowsAfterThreeAttempts()
    {
        _unitOfWork.ViolatedConstraint = ConstraintNames.AccountNumber;

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(
            () => _service.CreateAsync(CustomerId, CancellationToken.None));

        Assert.Equal(AccountNumberConstants.MaxGenerationAttempts, _accountNumbers.GeneratedCount);
    }

    [Fact]
    public async Task Create_OtherConstraintViolated_IsNotRetried()
    {
        _unitOfWork.ViolatedConstraint = "IX_Some_Other_Constraint";

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(
            () => _service.CreateAsync(CustomerId, CancellationToken.None));

        Assert.Equal(1, _accountNumbers.GeneratedCount);
    }

    [Fact]
    public async Task Get_UnknownAccount_ReturnsNotFound()
    {
        var result = await _service.GetAsync(5, CancellationToken.None);

        Assert.Equal(AccountErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task List_ReturnsRequestedPage_WithTotalCount()
    {
        for (var i = 0; i < 3; i++)
        {
            await _service.CreateAsync(CustomerId, CancellationToken.None);
        }

        var result = await _service.ListByCustomerAsync(CustomerId, new PagedQuery(2, 2), CancellationToken.None);

        Assert.Equal(3, Assert.Single(result.Value!.Items).Id);
        Assert.Equal(3, result.Value.TotalCount);
    }

    [Fact]
    public async Task List_UnknownCustomer_ReturnsNotFound()
    {
        var result = await _service.ListByCustomerAsync(99, new PagedQuery(), CancellationToken.None);

        Assert.Equal(CustomerErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task List_InvalidPaging_ReturnsValidationError()
    {
        var result = await _service.ListByCustomerAsync(CustomerId, new PagedQuery(0, 10), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateStatus_DeactivatesAndReactivatesAccount()
    {
        await _service.CreateAsync(CustomerId, CancellationToken.None);

        var deactivated = await _service.UpdateStatusAsync(1, new UpdateAccountStatusRequest(false), CancellationToken.None);
        var reactivated = await _service.UpdateStatusAsync(1, new UpdateAccountStatusRequest(true), CancellationToken.None);

        Assert.False(deactivated.Value!.IsActive);
        Assert.True(reactivated.Value!.IsActive);
        Assert.Equal(3, _unitOfWork.SaveCount);
        Assert.Equal(2, _unitOfWork.BeginCount);
        Assert.Equal(2, _unitOfWork.CommitCount);
    }

    [Fact]
    public async Task UpdateStatus_LockNotAcquired_ReturnsConcurrencyConflict_AndRollsBack()
    {
        await _service.CreateAsync(CustomerId, CancellationToken.None);
        _accounts.LockException = new ConcurrencyConflictException(new Exception("fake"));

        var result = await _service.UpdateStatusAsync(1, new UpdateAccountStatusRequest(false), CancellationToken.None);

        Assert.Equal(AccountErrors.ConcurrencyConflict, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.Equal(0, _unitOfWork.CommitCount);
        Assert.True(_accounts.Accounts[0].IsActive);
    }

    [Fact]
    public async Task UpdateStatus_MissingValue_ReturnsRequiredError()
    {
        var result = await _service.UpdateStatusAsync(1, new UpdateAccountStatusRequest(null), CancellationToken.None);

        var error = Assert.Single(result.Error!.FieldErrors!);
        Assert.Equal(ErrorCodes.Required, error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateStatus_UnknownAccount_ReturnsNotFound()
    {
        var result = await _service.UpdateStatusAsync(99, new UpdateAccountStatusRequest(false), CancellationToken.None);

        Assert.Equal(AccountErrors.NotFound, result.Error);
        Assert.Equal(1, _unitOfWork.RollbackCount);
    }

    [Fact]
    public async Task UpdateStatus_BeginFails_RollsBack_AndRethrows()
    {
        await _service.CreateAsync(CustomerId, CancellationToken.None);
        _unitOfWork.BeginException = new InvalidOperationException("boom");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, new UpdateAccountStatusRequest(false), CancellationToken.None));

        Assert.Equal(1, _unitOfWork.RollbackCount);
        Assert.True(_accounts.Accounts[0].IsActive);
    }
}
