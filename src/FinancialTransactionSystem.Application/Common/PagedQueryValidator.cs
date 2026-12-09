using FinancialTransactionSystem.Application.Constants;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Common;

public class PagedQueryValidator : AbstractValidator<PagedQuery>
{
    public PagedQueryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, PagingConstants.MaxPageSize)
            .WithErrorCode(ErrorCodes.OutOfRange);

        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode(ErrorCodes.OutOfRange)
            .Must((query, page) => OffsetFitsInInt(page, query.PageSize))
            .WithErrorCode(ErrorCodes.OutOfRange);
    }

    private static bool OffsetFitsInInt(int page, int pageSize)
    {
        return (long)(page - 1) * pageSize <= int.MaxValue;
    }
}
