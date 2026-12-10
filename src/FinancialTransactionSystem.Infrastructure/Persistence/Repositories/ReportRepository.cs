using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Reports;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionSystem.Infrastructure.Persistence.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _dbContext;

    public ReportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PeriodTotalRow>> GetPeriodTotalsAsync(
        DateTime from, DateTime to, ReportPeriod period, CancellationToken cancellationToken)
    {
        var unit = ToDateTruncUnit(period);
        var succeeded = nameof(TransactionStatus.Succeeded);

        var rows = await _dbContext.Database
            .SqlQuery<PeriodTotalSqlRow>($"""
                SELECT date_trunc({unit}, "CreatedAt" AT TIME ZONE 'UTC')::date AS "PeriodStart",
                       "Type",
                       COUNT(*) AS "Count",
                       SUM("Amount") AS "Amount"
                FROM "Transactions"
                WHERE "Status" = {succeeded} AND "CreatedAt" >= {from} AND "CreatedAt" < {to}
                GROUP BY 1, 2
                """)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new PeriodTotalRow(
                row.PeriodStart, Enum.Parse<TransactionType>(row.Type), row.Count, row.Amount))
            .ToList();
    }

    public async Task<IReadOnlyList<AccountFlowRow>> GetAccountFlowsAsync(
        long accountId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        return await CreatedBetween(from, to)
            .Where(t => t.Status == TransactionStatus.Succeeded
                && (t.SourceAccountId == accountId || t.TargetAccountId == accountId))
            .GroupBy(t => new { t.Type, IsIncoming = t.TargetAccountId == accountId })
            .Select(group => new AccountFlowRow(
                group.Key.Type, group.Key.IsIncoming, group.LongCount(), group.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StatusCountRow>> GetStatusCountsAsync(
        DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        return await CreatedBetween(from, to)
            .GroupBy(t => new { t.Type, t.Status, t.FailureCode })
            .Select(group => new StatusCountRow(
                group.Key.Type, group.Key.Status, group.Key.FailureCode, group.LongCount()))
            .ToListAsync(cancellationToken);
    }

    private static string ToDateTruncUnit(ReportPeriod period)
    {
        return period switch
        {
            ReportPeriod.Day => "day",
            ReportPeriod.Week => "week",
            ReportPeriod.Month => "month",
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
        };
    }

    private IQueryable<Transaction> CreatedBetween(DateTime? from, DateTime? to)
    {
        var transactions = _dbContext.Transactions.AsNoTracking();

        if (from is { } start)
        {
            transactions = transactions.Where(t => t.CreatedAt >= start);
        }

        if (to is { } end)
        {
            transactions = transactions.Where(t => t.CreatedAt < end);
        }

        return transactions;
    }
}
