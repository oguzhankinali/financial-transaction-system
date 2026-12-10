using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Enums;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Reports;

public class ReportService : IReportService
{
    private readonly IReportRepository _reports;
    private readonly IAccountRepository _accounts;
    private readonly IValidator<ReportSummaryQuery> _summaryValidator;
    private readonly IValidator<ReportRangeQuery> _rangeValidator;

    public ReportService(
        IReportRepository reports,
        IAccountRepository accounts,
        IValidator<ReportSummaryQuery> summaryValidator,
        IValidator<ReportRangeQuery> rangeValidator)
    {
        _reports = reports;
        _accounts = accounts;
        _summaryValidator = summaryValidator;
        _rangeValidator = rangeValidator;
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

    public async Task<Result<AccountReportResponse>> GetAccountReportAsync(
        long accountId, ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var utcQuery = query with { From = query.From.AsUtc(), To = query.To.AsUtc() };

        var validation = await _rangeValidator.ValidateAsync(utcQuery, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AccountReportResponse>.Failure(Error.Validation(validation));
        }

        if (!await _accounts.ExistsAsync(accountId, cancellationToken))
        {
            return Result<AccountReportResponse>.Failure(AccountErrors.NotFound);
        }

        var rows = await _reports.GetAccountFlowsAsync(accountId, utcQuery.From, utcQuery.To, cancellationToken);

        var deposits = rows.Where(row => row.Type == TransactionType.Deposit).ToList();
        var withdrawals = rows.Where(row => row.Type == TransactionType.Withdraw).ToList();
        var incoming = rows.Where(row => row.Type == TransactionType.Transfer && row.IsIncoming).ToList();
        var outgoing = rows.Where(row => row.Type == TransactionType.Transfer && !row.IsIncoming).ToList();

        var totalIn = deposits.Sum(row => row.Amount) + incoming.Sum(row => row.Amount);
        var totalOut = withdrawals.Sum(row => row.Amount) + outgoing.Sum(row => row.Amount);

        return Result<AccountReportResponse>.Success(new AccountReportResponse(
            accountId,
            utcQuery.From,
            utcQuery.To,
            deposits.Sum(row => row.Count),
            deposits.Sum(row => row.Amount),
            withdrawals.Sum(row => row.Count),
            withdrawals.Sum(row => row.Amount),
            incoming.Sum(row => row.Count),
            incoming.Sum(row => row.Amount),
            outgoing.Sum(row => row.Count),
            outgoing.Sum(row => row.Amount),
            totalIn,
            totalOut,
            totalIn - totalOut));
    }

    public async Task<Result<StatusReportResponse>> GetStatusReportAsync(
        ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var utcQuery = query with { From = query.From.AsUtc(), To = query.To.AsUtc() };

        var validation = await _rangeValidator.ValidateAsync(utcQuery, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<StatusReportResponse>.Failure(Error.Validation(validation));
        }

        var rows = await _reports.GetStatusCountsAsync(utcQuery.From, utcQuery.To, cancellationToken);

        var byType = Enum.GetValues<TransactionType>()
            .Select(type => new TypeStatusResponse(
                type,
                CountOf(rows.Where(row => row.Type == type), TransactionStatus.Succeeded),
                CountOf(rows.Where(row => row.Type == type), TransactionStatus.Failed)))
            .ToList();

        var failureReasons = rows
            .Where(row => row.Status == TransactionStatus.Failed)
            .GroupBy(row => row.FailureCode!)
            .Select(group => new FailureReasonResponse(group.Key, group.Sum(row => row.Count)))
            .OrderByDescending(reason => reason.Count)
            .ThenBy(reason => reason.FailureCode, StringComparer.Ordinal)
            .ToList();

        var succeeded = CountOf(rows, TransactionStatus.Succeeded);
        var failed = CountOf(rows, TransactionStatus.Failed);

        return Result<StatusReportResponse>.Success(new StatusReportResponse(
            utcQuery.From, utcQuery.To, succeeded + failed, succeeded, failed, byType, failureReasons));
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

    private static long CountOf(IEnumerable<StatusCountRow> rows, TransactionStatus status)
    {
        return rows.Where(row => row.Status == status).Sum(row => row.Count);
    }
}
