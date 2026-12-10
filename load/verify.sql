-- Consistency check after a load stage. Variables: since (last transaction id before the stage)
-- and start (total balance before the stage). Prints one line:
-- ledger mismatches | money not conserved | negative balances | new succeeded | new failed | deadlocks
WITH movements AS (
    SELECT "TargetAccountId" AS id, "Amount" AS delta
    FROM "Transactions" WHERE "Status" = 'Succeeded' AND "TargetAccountId" IS NOT NULL
    UNION ALL
    SELECT "SourceAccountId", -"Amount"
    FROM "Transactions" WHERE "Status" = 'Succeeded' AND "SourceAccountId" IS NOT NULL
),
ledger AS (
    SELECT id, SUM(delta) AS balance FROM movements GROUP BY id
),
stage AS (
    SELECT "Type", "Status", "Amount" FROM "Transactions" WHERE "Id" > :since
)
SELECT
    (SELECT count(*) FROM "Accounts" a LEFT JOIN ledger l ON l.id = a."Id"
        WHERE a."Balance" <> COALESCE(l.balance, 0)),
    (SELECT SUM("Balance") FROM "Accounts")
        - :start
        - (SELECT COALESCE(SUM(CASE "Type" WHEN 'Deposit' THEN "Amount" WHEN 'Withdraw' THEN -"Amount" ELSE 0 END), 0)
            FROM stage WHERE "Status" = 'Succeeded'),
    (SELECT count(*) FROM "Accounts" WHERE "Balance" < 0),
    (SELECT count(*) FROM stage WHERE "Status" = 'Succeeded'),
    (SELECT count(*) FROM stage WHERE "Status" = 'Failed'),
    (SELECT deadlocks FROM pg_stat_database WHERE datname = current_database());
