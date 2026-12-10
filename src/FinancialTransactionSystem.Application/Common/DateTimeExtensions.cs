namespace FinancialTransactionSystem.Application.Common;

public static class DateTimeExtensions
{
    // Model binding already converts values with an offset to UTC; values without one are read as UTC.
    public static DateTime? AsUtc(this DateTime? value)
    {
        if (value is { Kind: DateTimeKind.Local } local)
        {
            return local.ToUniversalTime();
        }

        return value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }
}
