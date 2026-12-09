namespace FinancialTransactionSystem.Application.Common;

public static class TimeProviderExtensions
{
    private const long TicksPerMicrosecond = 10;

    public static DateTime GetUtcDateTime(this TimeProvider timeProvider)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        return new DateTime(utcNow.Ticks - utcNow.Ticks % TicksPerMicrosecond, DateTimeKind.Utc);
    }
}
