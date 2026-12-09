using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;

namespace FinancialTransactionSystem.UnitTests.Customers;

public class TimeProviderExtensionsTests
{
    [Fact]
    public void GetUtcDateTime_TruncatesToMicroseconds_ToMatchDatabasePrecision()
    {
        var withSubMicrosecond = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);
        var provider = new FixedTimeProvider(withSubMicrosecond);

        var result = provider.GetUtcDateTime();

        Assert.Equal(1_234_560, result.Ticks - new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc).Ticks);
        Assert.Equal(DateTimeKind.Utc, result.Kind);
    }
}
