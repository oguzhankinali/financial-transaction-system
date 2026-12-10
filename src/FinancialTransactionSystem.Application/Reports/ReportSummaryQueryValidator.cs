using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Reports;

public class ReportSummaryQueryValidator : AbstractValidator<ReportSummaryQuery>
{
    public ReportSummaryQueryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(query => query.From)
            .NotNull().WithErrorCode(ErrorCodes.Required);

        RuleFor(query => query.To)
            .NotNull().WithErrorCode(ErrorCodes.Required)
            .ValidRangeEnd((ReportSummaryQuery query) => query.From)
            .Must((query, to) => !(to - query.From > TimeSpan.FromDays(ReportConstants.MaxSummaryRangeDays)))
            .WithErrorCode(ErrorCodes.OutOfRange);

        RuleFor(query => query.Period)
            .IsInEnum().WithErrorCode(ErrorCodes.InvalidValue);
    }
}
