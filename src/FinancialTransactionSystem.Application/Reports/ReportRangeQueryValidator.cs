using FinancialTransactionSystem.Application.Common;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Reports;

public class ReportRangeQueryValidator : AbstractValidator<ReportRangeQuery>
{
    public ReportRangeQueryValidator()
    {
        RuleFor(query => query.To).ValidRangeEnd((ReportRangeQuery query) => query.From);
    }
}
