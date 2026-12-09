using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Transactions;

public static class RequestHash
{
    public static string Compute(TransactionType type, long? sourceAccountId, long? targetAccountId, decimal amount)
    {
        var canonical = string.Join('|',
            type,
            sourceAccountId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            targetAccountId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            amount.ToString("F2", CultureInfo.InvariantCulture));

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
