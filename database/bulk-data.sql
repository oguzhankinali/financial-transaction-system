-- Test data for query plan measurements: 1,000 customers, 2,000 accounts, 1,000,000 transactions.
-- Run with psql on an empty, migrated database. Never run it against data you want to keep.
\set ON_ERROR_STOP on

BEGIN;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM "Customers") OR EXISTS (SELECT 1 FROM "Transactions") THEN
        RAISE EXCEPTION 'bulk-data.sql runs only on an empty database';
    END IF;
END $$;

SELECT setseed(0.42);

INSERT INTO "Customers" ("FirstName", "LastName", "Email", "CreatedAt", "UpdatedAt")
SELECT 'Bulk', 'Customer ' || n, 'bulk' || n || '@example.test', '2024-12-31T00:00:00Z', '2024-12-31T00:00:00Z'
FROM generate_series(1, 1000) AS n;

INSERT INTO "Accounts" ("CustomerId", "AccountNumber", "Balance", "IsActive", "CreatedAt")
SELECT c."Id", '9' || lpad((c.position * 10 + k)::text, 15, '0'), 0, TRUE, '2024-12-31T00:00:00Z'
FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") AS position FROM "Customers") AS c
CROSS JOIN generate_series(1, 2) AS k
ORDER BY c.position, k;

CREATE TEMP TABLE bulk_accounts ON COMMIT DROP AS
SELECT row_number() OVER (ORDER BY "Id") AS position, "Id" AS id FROM "Accounts";

-- An opening deposit per account keeps every balance positive.
INSERT INTO "Transactions" ("ReferenceNo", "IdempotencyKey", "RequestHash", "Type", "Status", "Amount",
    "SourceAccountId", "TargetAccountId", "FailureCode", "CreatedAt", "CompletedAt")
SELECT 'TRX-BULK-' || position, 'bulk-' || position, 'bulk', 'Deposit', 'Succeeded', 500000.00,
    NULL, id, NULL,
    timestamptz '2025-01-01T00:00:00Z' + position * interval '1 second',
    timestamptz '2025-01-01T00:00:00Z' + position * interval '1 second'
FROM bulk_accounts
ORDER BY position;

-- 998,000 movements: 20% deposit, 20% withdraw, 60% transfer, about 5% failed.
-- The first account takes part in about 10% of them, to measure a very busy account.
CREATE TEMP TABLE bulk_rows ON COMMIT DROP AS
SELECT n,
    CASE WHEN type_roll < 0.2 THEN 'Deposit' WHEN type_roll < 0.4 THEN 'Withdraw' ELSE 'Transfer' END AS type,
    first_position,
    -- never equal to first_position, because the offset is at most 1998
    (first_position + other_offset) % 2000 + 1 AS second_position,
    direction_roll < 0.5 AS first_is_source,
    amount,
    failed
FROM (
    SELECT n,
        random() AS type_roll,
        CASE WHEN random() < 0.1 THEN 1 ELSE 2 + floor(random() * 1999)::int END AS first_position,
        floor(random() * 1999)::int AS other_offset,
        random() AS direction_roll,
        (1 + floor(random() * 49900) / 100)::numeric(18, 2) AS amount,
        random() < 0.05 AS failed
    FROM generate_series(1, 998000) AS n
) AS rolls;

INSERT INTO "Transactions" ("ReferenceNo", "IdempotencyKey", "RequestHash", "Type", "Status", "Amount",
    "SourceAccountId", "TargetAccountId", "FailureCode", "CreatedAt", "CompletedAt")
SELECT 'TRX-BULK-' || (2000 + r.n), 'bulk-' || (2000 + r.n), 'bulk', r.type,
    CASE WHEN r.failed THEN 'Failed' ELSE 'Succeeded' END,
    r.amount,
    CASE r.type WHEN 'Deposit' THEN NULL WHEN 'Withdraw' THEN a.id
        ELSE CASE WHEN r.first_is_source THEN a.id ELSE b.id END END,
    CASE r.type WHEN 'Deposit' THEN a.id WHEN 'Withdraw' THEN NULL
        ELSE CASE WHEN r.first_is_source THEN b.id ELSE a.id END END,
    CASE WHEN NOT r.failed THEN NULL WHEN r.type = 'Deposit' THEN 'AccountInactive' ELSE 'InsufficientBalance' END,
    timestamptz '2025-01-02T00:00:00Z' + r.n * interval '60 seconds',
    timestamptz '2025-01-02T00:00:00Z' + r.n * interval '60 seconds'
FROM bulk_rows AS r
JOIN bulk_accounts AS a ON a.position = r.first_position
JOIN bulk_accounts AS b ON b.position = r.second_position
ORDER BY r.n;

UPDATE "Accounts" AS account
SET "Balance" = ledger.balance
FROM (
    SELECT id, SUM(delta) AS balance
    FROM (
        SELECT "TargetAccountId" AS id, "Amount" AS delta
        FROM "Transactions" WHERE "Status" = 'Succeeded' AND "TargetAccountId" IS NOT NULL
        UNION ALL
        SELECT "SourceAccountId", -"Amount"
        FROM "Transactions" WHERE "Status" = 'Succeeded' AND "SourceAccountId" IS NOT NULL
    ) AS movements
    GROUP BY id
) AS ledger
WHERE account."Id" = ledger.id;

COMMIT;

-- Fresh planner statistics and visibility map before measuring.
VACUUM (ANALYZE);
