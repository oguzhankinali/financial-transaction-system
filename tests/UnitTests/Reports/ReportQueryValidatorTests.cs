using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Application.Reports;

namespace FinancialTransactionSystem.UnitTests.Reports;

public class ReportQueryValidatorTests
{
    private static readonly DateTime Day = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly ReportSummaryQueryValidator _summaryValidator = new();
    private readonly ReportRangeQueryValidator _rangeValidator = new();

    public static TheoryData<ReportSummaryQuery> ValidSummaryQueries => new()
    {
        new ReportSummaryQuery(Day, Day.AddDays(1)),
        new ReportSummaryQuery(Day, Day.AddDays(ReportConstants.MaxSummaryRangeDays), ReportPeriod.Month)
    };

    public static TheoryData<ReportSummaryQuery, string, string> InvalidSummaryQueries => new()
    {
        { new ReportSummaryQuery(To: Day), "From", ErrorCodes.Required },
        { new ReportSummaryQuery(From: Day), "To", ErrorCodes.Required },
        { new ReportSummaryQuery(Day, Day), "To", ErrorCodes.OutOfRange },
        { new ReportSummaryQuery(Day, Day.AddDays(-1)), "To", ErrorCodes.OutOfRange },
        {
            new ReportSummaryQuery(Day, Day.AddDays(ReportConstants.MaxSummaryRangeDays).AddTicks(10)),
            "To", ErrorCodes.OutOfRange
        },
        { new ReportSummaryQuery(Day, Day.AddDays(1), (ReportPeriod)99), "Period", ErrorCodes.InvalidValue }
    };

    public static TheoryData<ReportRangeQuery> ValidRangeQueries => new()
    {
        new ReportRangeQuery(),
        new ReportRangeQuery(From: Day),
        new ReportRangeQuery(To: Day),
        new ReportRangeQuery(Day, Day.AddYears(10))
    };

    [Theory]
    [MemberData(nameof(ValidSummaryQueries))]
    public void Summary_AcceptsValidQuery(ReportSummaryQuery query)
    {
        Assert.True(_summaryValidator.Validate(query).IsValid);
    }

    [Theory]
    [MemberData(nameof(InvalidSummaryQueries))]
    public void Summary_RejectsInvalidQuery(ReportSummaryQuery query, string field, string code)
    {
        var error = Assert.Single(_summaryValidator.Validate(query).Errors);

        Assert.Equal(field, error.PropertyName);
        Assert.Equal(code, error.ErrorCode);
    }

    [Theory]
    [MemberData(nameof(ValidRangeQueries))]
    public void Range_AcceptsValidQuery(ReportRangeQuery query)
    {
        Assert.True(_rangeValidator.Validate(query).IsValid);
    }

    [Fact]
    public void Range_RejectsEmptyRange()
    {
        var error = Assert.Single(_rangeValidator.Validate(new ReportRangeQuery(Day, Day)).Errors);

        Assert.Equal("To", error.PropertyName);
        Assert.Equal(ErrorCodes.OutOfRange, error.ErrorCode);
    }
}
