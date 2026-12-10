using FluentValidation;

namespace FinancialTransactionSystem.Application.Common;

public class PagedQueryValidator : AbstractValidator<PagedQuery>
{
    public PagedQueryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(query => query.PageSize).ValidPageSize();
        RuleFor(query => query.Page).ValidPage((PagedQuery query) => query.PageSize);
    }
}
