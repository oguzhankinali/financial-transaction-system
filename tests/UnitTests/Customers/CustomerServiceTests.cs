using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.Domain.Constants;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;

namespace FinancialTransactionSystem.UnitTests.Customers;

public class CustomerServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeCustomerRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CustomerService _service;

    public CustomerServiceTests()
    {
        _service = new CustomerService(
            _repository,
            _unitOfWork,
            new SaveCustomerRequestValidator(),
            new PagedQueryValidator(),
            new FixedTimeProvider(Now));
    }

    private static SaveCustomerRequest Request(string email = "ayse@example.com") =>
        new("Ayse", "Yilmaz", email);

    [Fact]
    public async Task Create_ValidRequest_SavesCustomerWithNormalizedEmail()
    {
        var result = await _service.CreateAsync(Request("  Ayse@Example.COM "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("ayse@example.com", result.Value!.Email);
        Assert.Equal(1, result.Value.Id);
        Assert.Equal(Now.UtcDateTime, result.Value.CreatedAt);
        Assert.Single(_repository.Customers);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_InvalidRequest_ReturnsValidationError_AndSavesNothing()
    {
        var result = await _service.CreateAsync(new SaveCustomerRequest("", "Yilmaz", "not-an-email"), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(ErrorCodes.ValidationFailed, result.Error.Code);
        Assert.Contains(result.Error.FieldErrors!, e => e.Field == "FirstName" && e.Code == ErrorCodes.Required);
        Assert.Contains(result.Error.FieldErrors!, e => e.Field == "Email" && e.Code == ErrorCodes.InvalidEmail);
        Assert.Empty(_repository.Customers);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_TooLongName_ReturnsMaxLengthError()
    {
        var request = new SaveCustomerRequest(new string('a', FieldLengths.Name + 1), "Yilmaz", "a@example.com");

        var result = await _service.CreateAsync(request, CancellationToken.None);

        Assert.Contains(result.Error!.FieldErrors!, e => e.Field == "FirstName" && e.Code == ErrorCodes.MaxLength);
    }

    [Fact]
    public async Task Create_NullFields_ReturnsRequiredErrors_InsteadOfThrowing()
    {
        var request = new SaveCustomerRequest(null!, null!, null!);

        var result = await _service.CreateAsync(request, CancellationToken.None);

        Assert.Equal(3, result.Error!.FieldErrors!.Count(e => e.Code == ErrorCodes.Required));
    }

    [Fact]
    public async Task Create_DuplicateEmailIgnoringCase_ReturnsConflict()
    {
        await _service.CreateAsync(Request("ayse@example.com"), CancellationToken.None);

        var result = await _service.CreateAsync(Request("AYSE@example.com"), CancellationToken.None);

        Assert.Equal(CustomerErrors.DuplicateEmail, result.Error);
        Assert.Single(_repository.Customers);
    }

    [Fact]
    public async Task Create_EmailConstraintViolatedOnSave_ReturnsDuplicateEmail()
    {
        _unitOfWork.ViolatedConstraint = ConstraintNames.CustomerEmail;

        var result = await _service.CreateAsync(Request(), CancellationToken.None);

        Assert.Equal(CustomerErrors.DuplicateEmail, result.Error);
    }

    [Fact]
    public async Task Create_OtherConstraintViolatedOnSave_IsNotTreatedAsDuplicateEmail()
    {
        _unitOfWork.ViolatedConstraint = "IX_Some_Other_Constraint";

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(
            () => _service.CreateAsync(Request(), CancellationToken.None));
    }

    [Fact]
    public async Task Update_ExistingCustomer_ChangesDetails()
    {
        await _service.CreateAsync(Request(), CancellationToken.None);

        var result = await _service.UpdateAsync(1, new SaveCustomerRequest("Fatma", "Demir", "Fatma@Example.com"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Fatma", result.Value!.FirstName);
        Assert.Equal("fatma@example.com", result.Value.Email);
    }

    [Fact]
    public async Task Update_KeepingOwnEmail_Succeeds()
    {
        await _service.CreateAsync(Request(), CancellationToken.None);

        var result = await _service.UpdateAsync(1, new SaveCustomerRequest("Ayse", "Kaya", "AYSE@example.com"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Kaya", result.Value!.LastName);
    }

    [Fact]
    public async Task Update_EmailOfAnotherCustomer_ReturnsConflict()
    {
        await _service.CreateAsync(Request("a@example.com"), CancellationToken.None);
        await _service.CreateAsync(Request("b@example.com"), CancellationToken.None);

        var result = await _service.UpdateAsync(2, Request("a@example.com"), CancellationToken.None);

        Assert.Equal(CustomerErrors.DuplicateEmail, result.Error);
        Assert.Equal("b@example.com", _repository.Customers[1].Email);
    }

    [Fact]
    public async Task Update_UnknownCustomer_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(99, Request(), CancellationToken.None);

        Assert.Equal(CustomerErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Update_InvalidRequest_ReturnsValidationError_BeforeLookingUpCustomer()
    {
        var result = await _service.UpdateAsync(99, new SaveCustomerRequest("", "", ""), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Get_UnknownCustomer_ReturnsNotFound()
    {
        var result = await _service.GetAsync(5, CancellationToken.None);

        Assert.Equal(ErrorCodes.CustomerNotFound, result.Error!.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task List_ReturnsRequestedPage_WithTotalCount()
    {
        for (var i = 1; i <= 5; i++)
        {
            await _service.CreateAsync(Request($"c{i}@example.com"), CancellationToken.None);
        }

        var result = await _service.ListAsync(new PagedQuery(2, 2), CancellationToken.None);

        Assert.Equal(new long[] { 3, 4 }, result.Value!.Items.Select(c => c.Id));
        Assert.Equal(5, result.Value.TotalCount);
    }

    [Fact]
    public async Task List_InvalidPaging_ReturnsValidationError()
    {
        var result = await _service.ListAsync(new PagedQuery(0, PagingConstants.MaxPageSize + 1), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }
}
