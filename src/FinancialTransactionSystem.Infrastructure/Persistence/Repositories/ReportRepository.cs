using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Reports;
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
}
