using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;
using Npgsql;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class ConcurrencyTests : IntegrationTestBase
{
    public ConcurrencyTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Transfer_FromHigherToLowerId_WaitsOnLowerId_WithoutHoldingHigherId()
    {
        var (lower, higher) = await CreateTwoAccountsAsync();
        await TransactionApi.DepositAsync(Client, higher.Id, 100m);

        Task<HttpResponseMessage> transfer;
        await using (var gate = await Factory.LockAccountRowAsync(lower.Id))
        {
            transfer = TransactionApi.TransferAsync(Client, higher.Id, lower.Id, 10m, "key-1");
            var waiter = Assert.Single(await Factory.WaitForAccountLockWaitersAsync(1));

            Assert.Equal(new[] { gate.ProcessID }, await Factory.GetBlockingPidsAsync(waiter));
            Assert.True(await Factory.TryLockAccountRowWithoutWaitingAsync(higher.Id));
        }

        Assert.Equal(HttpStatusCode.Created, (await transfer).StatusCode);
    }

    [Fact]
    public async Task ConcurrentTransfers_InAllDirections_SucceedWithoutDeadlock_AndKeepTheTotal()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var ids = new List<long>();
        for (var i = 0; i < 3; i++)
        {
            var account = await AccountApi.CreateAsync(Client, customer.Id);
            await TransactionApi.DepositAsync(Client, account.Id, 1000m);
            ids.Add(account.Id);
        }

        var transfers = new List<(long Source, long Target, decimal Amount)>();
        foreach (var source in ids)
        {
            foreach (var target in ids.Where(id => id != source))
            {
                transfers.Add((source, target, 10m));
                transfers.Add((source, target, 20m));
                transfers.Add((source, target, 30m));
            }
        }

        var responses = await Task.WhenAll(transfers.Select((t, index) =>
            TransactionApi.TransferAsync(Client, t.Source, t.Target, t.Amount, $"key-{index}")));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        foreach (var id in ids)
        {
            var expected = 1000m
                + transfers.Where(t => t.Target == id).Sum(t => t.Amount)
                - transfers.Where(t => t.Source == id).Sum(t => t.Amount);
            var balance = await TransactionApi.GetBalanceAsync(Client, id);

            Assert.Equal(expected, balance);
            Assert.Equal(balance, await Factory.GetLedgerBalanceAsync(id));
        }

        var total = 0m;
        foreach (var id in ids)
        {
            total += await TransactionApi.GetBalanceAsync(Client, id);
        }

        Assert.Equal(3000m, total);
    }

    [Fact]
    public async Task ParallelWithdrawals_NeverOverdraw_AndRecordEveryAttempt()
    {
        var (account, _) = await CreateTwoAccountsAsync();
        await TransactionApi.DepositAsync(Client, account.Id, 100m);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(index =>
            TransactionApi.PostAsync(Client, account.Id, TransactionApi.Withdraw, 10m, $"key-{index}")));

        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
        foreach (var rejected in responses.Where(r => r.StatusCode == HttpStatusCode.UnprocessableEntity))
        {
            Assert.Equal("InsufficientBalance", (await CustomerApi.ReadProblemAsync(rejected)).Code);
        }

        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, account.Id));
        Assert.Equal(0m, await Factory.GetLedgerBalanceAsync(account.Id));
        Assert.Equal(10, await Factory.CountTransactionsAsync("Withdraw", "Succeeded"));
        Assert.Equal(10, await Factory.CountTransactionsAsync("Withdraw", "Failed"));
        Assert.Equal(21, await Factory.CountRowsAsync("Transactions"));
    }

    [Fact]
    public async Task SameKey_SameRequest_Concurrently_CreatesOneTransaction_AndReturnsItToEveryCaller()
    {
        var (account, _) = await CreateTwoAccountsAsync();

        var responses = await SendThroughGateAsync(
            new[] { account.Id },
            Enumerable.Range(0, 5)
                .Select(_ => (Func<Task<HttpResponseMessage>>)(() =>
                    TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1")))
                .ToList());

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        var bodies = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<TransactionBody>(Ct)));
        Assert.Single(bodies.Select(b => b!.Id).Distinct());
        Assert.Single(bodies.Select(b => b!.ReferenceNo).Distinct());
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
        Assert.Equal(10m, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task SameKey_DifferentAmount_Concurrently_LetsOneWin_AndRejectsTheOther()
    {
        var (account, _) = await CreateTwoAccountsAsync();

        var responses = await SendThroughGateAsync(
            new[] { account.Id },
            new List<Func<Task<HttpResponseMessage>>>
            {
                () => TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 10m, "key-1"),
                () => TransactionApi.PostAsync(Client, account.Id, TransactionApi.Deposit, 20m, "key-1")
            });

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        var body = await winner.Content.ReadFromJsonAsync<TransactionBody>(Ct);
        Assert.Equal("IdempotencyKeyConflict", (await CustomerApi.ReadProblemAsync(loser)).Code);
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
        Assert.Equal(body!.Amount, await TransactionApi.GetBalanceAsync(Client, account.Id));
    }

    [Fact]
    public async Task SameKey_DifferentAccounts_Concurrently_ChangesOnlyTheWinningAccount()
    {
        var (first, second) = await CreateTwoAccountsAsync();

        var responses = await SendThroughGateAsync(
            new[] { first.Id, second.Id },
            new List<Func<Task<HttpResponseMessage>>>
            {
                () => TransactionApi.PostAsync(Client, first.Id, TransactionApi.Deposit, 10m, "key-1"),
                () => TransactionApi.PostAsync(Client, second.Id, TransactionApi.Deposit, 10m, "key-1")
            });

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("IdempotencyKeyConflict", (await CustomerApi.ReadProblemAsync(loser)).Code);
        var winningAccountId = (await winner.Content.ReadFromJsonAsync<TransactionBody>(Ct))!.TargetAccountId;
        var losingAccountId = winningAccountId == first.Id ? second.Id : first.Id;
        Assert.Equal(1, await Factory.CountRowsAsync("Transactions"));
        Assert.Equal(10m, await TransactionApi.GetBalanceAsync(Client, winningAccountId!.Value));
        Assert.Equal(0m, await TransactionApi.GetBalanceAsync(Client, losingAccountId));
    }

    [Fact]
    public async Task Deactivation_QueuedBeforeDeposit_MakesTheDepositFailAsInactive()
    {
        var (account, _) = await CreateTwoAccountsAsync();

        var (deactivate, deposit) = await RaceStatusChangeAndDepositAsync(account.Id, statusChangeFirst: true);

        var problem = await CustomerApi.ReadProblemAsync(deposit);
        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{account.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, deposit.StatusCode);
        Assert.Equal("AccountInactive", problem.Code);
        Assert.Equal("Failed:AccountInactive", await Factory.GetTransactionStatusAsync(problem.ReferenceNo!));
        Assert.False(stored!.IsActive);
        Assert.Equal(0m, stored.Balance);
    }

    [Fact]
    public async Task Deposit_QueuedBeforeDeactivation_SucceedsAndTheAccountEndsInactive()
    {
        var (account, _) = await CreateTwoAccountsAsync();

        var (deactivate, deposit) = await RaceStatusChangeAndDepositAsync(account.Id, statusChangeFirst: false);

        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{account.Id}", Ct);
        Assert.Equal(HttpStatusCode.Created, deposit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        Assert.Equal(10m, stored!.Balance);
        Assert.False(stored.IsActive);
    }

    private async Task<(HttpResponseMessage Deactivate, HttpResponseMessage Deposit)> RaceStatusChangeAndDepositAsync(
        long accountId, bool statusChangeFirst)
    {
        Task<HttpResponseMessage> Deactivate() =>
            Client.PatchAsJsonAsync($"/api/accounts/{accountId}/status", new { isActive = false }, Ct);
        Task<HttpResponseMessage> Deposit() =>
            TransactionApi.PostAsync(Client, accountId, TransactionApi.Deposit, 10m, "key-1");

        Task<HttpResponseMessage> firstRequest;
        Task<HttpResponseMessage> secondRequest;
        await using (var gate = await Factory.LockAccountRowAsync(accountId))
        {
            var deadline = DateTime.UtcNow.AddSeconds(2);

            firstRequest = statusChangeFirst ? Deactivate() : Deposit();
            var firstPid = Assert.Single(await Factory.WaitForAccountLockWaitersAsync(1, deadline));

            secondRequest = statusChangeFirst ? Deposit() : Deactivate();
            var secondPid = Assert.Single(
                await Factory.WaitForAccountLockWaitersAsync(2, deadline), pid => pid != firstPid);

            Assert.Contains(gate.ProcessID, await Factory.GetBlockingPidsAsync(firstPid));
            Assert.Contains(firstPid, await Factory.GetBlockingPidsAsync(secondPid));
        }

        var first = await firstRequest;
        var second = await secondRequest;
        return statusChangeFirst ? (first, second) : (second, first);
    }

    private async Task<HttpResponseMessage[]> SendThroughGateAsync(
        long[] lockedAccountIds, List<Func<Task<HttpResponseMessage>>> requests)
    {
        var gates = new List<NpgsqlConnection>();
        Task<HttpResponseMessage[]> pending;
        try
        {
            foreach (var accountId in lockedAccountIds)
            {
                gates.Add(await Factory.LockAccountRowAsync(accountId));
            }

            pending = Task.WhenAll(requests.Select(send => send()));
            await Factory.WaitForAccountLockWaitersAsync(requests.Count);
        }
        finally
        {
            foreach (var gate in gates)
            {
                await gate.DisposeAsync();
            }
        }

        return await pending;
    }

    private async Task<(AccountBody First, AccountBody Second)> CreateTwoAccountsAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var first = await AccountApi.CreateAsync(Client, customer.Id);
        var second = await AccountApi.CreateAsync(Client, customer.Id);
        return (first, second);
    }
}
