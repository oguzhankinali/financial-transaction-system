namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

// Rows are inserted directly so that creation times and amounts are exact. Account balances are not changed.
public static class TransactionSeed
{
    public static Task InsertAsync(
        ApiFactory factory,
        int number,
        string type,
        long? sourceId,
        long? targetId,
        decimal amount,
        string createdAt,
        string? failureCode = null)
    {
        var status = failureCode is null ? "Succeeded" : "Failed";

        return factory.ExecuteAsync(FormattableString.Invariant($"""
            INSERT INTO "Transactions" ("ReferenceNo", "IdempotencyKey", "RequestHash", "Type", "Status", "Amount",
                "SourceAccountId", "TargetAccountId", "FailureCode", "CreatedAt", "CompletedAt")
            VALUES ('TRX-SEED-{number}', 'seed-{number}', 'seed', '{type}', '{status}', {amount},
                {sourceId?.ToString() ?? "NULL"}, {targetId?.ToString() ?? "NULL"},
                {(failureCode is null ? "NULL" : $"'{failureCode}'")}, '{createdAt}', '{createdAt}')
            """));
    }
}
