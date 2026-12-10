using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Enums;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Reports;

public class ReportService : IReportService
{
    private readonly IReportRepository _reports;
    private readonly IValidator<ReportSummaryQuery> _summaryValidator;

    public ReportService(
        IReportRepository reports, IValidator<ReportSummaryQuery> summaryValidator)
    {
        _reports = reports;
        _summaryValidator = summaryValidator;
    }

    public async Task<Result<ReportSummaryResponse>> GetSummaryAsync(
        ReportSummaryQuery query, CancellationToken cancellationToken)
    {
        var utcQuery = query with { From = query.From.AsUtc(), To = query.To.AsUtc() };

        var validation = await _summaryValidator.ValidateAsync(utcQuery, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ReportSummaryResponse>.Failure(Error.Validation(validation));
        }

        var from = utcQuery.From!.Value;
        var to = utcQuery.To!.Value;
        var rows = await _reports.GetPeriodTotalsAsync(from, to, utcQuery.Period, cancellationToken);

        var periods = rows
            .GroupBy(row => row.PeriodStart)
            .OrderBy(group => group.Key)
            .Select(group => ToPeriod(group.Key, group.ToList()))
            .ToList();

        var inflow = periods.Sum(period => period.DepositAmount);
        var outflow = periods.Sum(period => period.WithdrawAmount);

        return Result<ReportSummaryResponse>.Success(new ReportSummaryResponse(
            from, to, utcQuery.Period, inflow, outflow, inflow - outflow, periods));
    }

    private static ReportPeriodResponse ToPeriod(DateOnly periodStart, IReadOnlyList<PeriodTotalRow> rows)
    {
        var deposits = rows.Where(row => row.Type == TransactionType.Deposit).ToList();
        var withdrawals = rows.Where(row => row.Type == TransactionType.Withdraw).ToList();
        var transfers = rows.Where(row => row.Type == TransactionType.Transfer).ToList();

        return new ReportPeriodResponse(
            periodStart,
            deposits.Sum(row => row.Count),
            deposits.Sum(row => row.Amount),
            withdrawals.Sum(row => row.Count),
            withdrawals.Sum(row => row.Amount),
            transfers.Sum(row => row.Count),
            transfers.Sum(row => row.Amount));
    }
}
