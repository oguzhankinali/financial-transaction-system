using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.UnitTests.Transactions;

public class TransactionHistoryQueryValidatorTests
{
    private static readonly DateTime Day = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly TransactionHistoryQueryValidator _validator = new();

    public static TheoryData<TransactionHistoryQuery> ValidQueries => new()
    {
        new TransactionHistoryQuery(),
        new TransactionHistoryQuery(From: Day),
        new TransactionHistoryQuery(To: Day),
        new TransactionHistoryQuery(From: Day, To: Day.AddTicks(10)),
        new TransactionHistoryQuery(MinAmount: 0m),
        new TransactionHistoryQuery(MinAmount: 10.50m, MaxAmount: 10.50m),
        new TransactionHistoryQuery(MaxAmount: decimal.MaxValue)
    };

    public static TheoryData<TransactionHistoryQuery, string, string> InvalidQueries => new()
    {
        { new TransactionHistoryQuery(From: Day, To: Day), "To", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(From: Day, To: Day.AddDays(-1)), "To", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(MinAmount: -0.01m), "MinAmount", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(MaxAmount: -1m), "MaxAmount", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(MinAmount: 1.001m), "MinAmount", ErrorCodes.TooManyDecimalPlaces },
        { new TransactionHistoryQuery(MaxAmount: 1.001m), "MaxAmount", ErrorCodes.TooManyDecimalPlaces },
        { new TransactionHistoryQuery(MinAmount: 20m, MaxAmount: 10m), "MaxAmount", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(Page: 0), "Page", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(PageSize: PagingConstants.MaxPageSize + 1), "PageSize", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(Page: int.MaxValue), "Page", ErrorCodes.OutOfRange },
        { new TransactionHistoryQuery(Type: (TransactionType)99), "Type", ErrorCodes.InvalidValue },
        { new TransactionHistoryQuery(SortBy: (TransactionSortField)99), "SortBy", ErrorCodes.InvalidValue },
        { new TransactionHistoryQuery(SortDir: (SortDirection)99), "SortDir", ErrorCodes.InvalidValue }
    };

    [Theory]
    [MemberData(nameof(ValidQueries))]
    public void Validate_AcceptsValidQuery(TransactionHistoryQuery query)
    {
        Assert.True(_validator.Validate(query).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public void Validate_RejectsInvalidQuery(TransactionHistoryQuery query, string field, string code)
    {
        var result = _validator.Validate(query);

        var error = Assert.Single(result.Errors);
        Assert.Equal(field, error.PropertyName);
        Assert.Equal(code, error.ErrorCode);
    }
}
