using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Exceptions;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.IntegrationTests.Transactions;

public class UnitOfWorkTests : IntegrationTestBase
{
    public UnitOfWorkTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Rollback_AfterLockTimeout_ReleasesTheTransaction_SoTheSameScopeCanStartAgain()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        var account = await AccountApi.CreateAsync(Client, customer.Id);
        using var scope = Factory.Services.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();

        await using (await Factory.LockAccountRowAsync(account.Id))
        {
            await unitOfWork.BeginTransactionAsync(Ct);
            await Assert.ThrowsAsync<ConcurrencyConflictException>(
                () => accounts.GetByIdForUpdateAsync(account.Id, Ct));
            await unitOfWork.RollbackAsync();
        }

        await unitOfWork.BeginTransactionAsync(Ct);
        var locked = await accounts.GetByIdForUpdateAsync(account.Id, Ct);
        await unitOfWork.CommitAsync(Ct);

        Assert.Equal(account.Id, locked!.Id);
    }
}
