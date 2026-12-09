using System.Net;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Accounts;

public class UpdateAccountStatusTests : IntegrationTestBase
{
    public UpdateAccountStatusTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Patch_DeactivateThenActivate_PersistsEachState()
    {
        var account = await CreateAccountAsync();
        var url = $"/api/accounts/{account.Id}";

        var deactivate = await Client.PatchAsJsonAsync($"{url}/status", new { isActive = false }, Ct);
        var afterDeactivate = await Client.GetFromJsonAsync<AccountBody>(url, Ct);
        var activate = await Client.PatchAsJsonAsync($"{url}/status", new { isActive = true }, Ct);
        var afterActivate = await Client.GetFromJsonAsync<AccountBody>(url, Ct);

        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        Assert.False(afterDeactivate!.IsActive);
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        Assert.True(afterActivate!.IsActive);
    }

    [Fact]
    public async Task Patch_SameStatus_Returns200()
    {
        var account = await CreateAccountAsync();

        var response = await Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { isActive = true }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Patch_MissingValue_Returns400Required_AndKeepsStatus()
    {
        var account = await CreateAccountAsync();

        var response = await Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        var stored = await Client.GetFromJsonAsync<AccountBody>($"/api/accounts/{account.Id}", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "isActive" && e.Code == "Required");
        Assert.True(stored!.IsActive);
    }

    [Fact]
    public async Task Patch_WrongType_Returns400InvalidValue()
    {
        var account = await CreateAccountAsync();

        var response = await Client.PatchAsJsonAsync($"/api/accounts/{account.Id}/status", new { isActive = "no" }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(problem.Errors!, e => e.Field == "isActive" && e.Code == "InvalidValue");
    }

    [Fact]
    public async Task Patch_UnknownAccount_Returns404AccountNotFound()
    {
        var response = await Client.PatchAsJsonAsync("/api/accounts/999/status", new { isActive = false }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("AccountNotFound", problem.Code);
    }

    private async Task<AccountBody> CreateAccountAsync()
    {
        var customer = await CustomerApi.CreateAsync(Client, "ayse@example.com");
        return await AccountApi.CreateAsync(Client, customer.Id);
    }
}
