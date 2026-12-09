using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;

namespace FinancialTransactionSystem.UnitTests.Customers;

public class PagedQueryValidatorTests
{
    private readonly PagedQueryValidator _validator = new();

    public static TheoryData<int, int> ValidQueries => new()
    {
        { 1, 1 },
        { 1, PagingConstants.MaxPageSize },
        { 10_000, 20 }
    };

    public static TheoryData<int, int> InvalidQueries => new()
    {
        { 0, 20 },
        { -1, 20 },
        { 1, 0 },
        { 1, -5 },
        { 1, PagingConstants.MaxPageSize + 1 },
        { int.MaxValue, PagingConstants.MaxPageSize }
    };

    [Theory]
    [MemberData(nameof(ValidQueries))]
    public void Validate_AcceptsValidPaging(int page, int pageSize)
    {
        var result = _validator.Validate(new PagedQuery(page, pageSize));

        Assert.True(result.IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public void Validate_RejectsInvalidPaging_IncludingOffsetOverflow(int page, int pageSize)
    {
        var result = _validator.Validate(new PagedQuery(page, pageSize));

        Assert.False(result.IsValid);
        Assert.All(result.Errors, e => Assert.Equal(ErrorCodes.OutOfRange, e.ErrorCode));
    }
}
