using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using FinancialTransactionSystem.IntegrationTests.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FinancialTransactionSystem.IntegrationTests.Auth;

public class LoginTests : IntegrationTestBase, IDisposable
{
    private const string LoginUrl = "/api/auth/login";

    private readonly WebApplicationFactory<Program> _freshHost;

    public LoginTests(ApiFactory factory) : base(factory)
    {
        _freshHost = factory.WithWebHostBuilder(_ => { });
    }

    public void Dispose()
    {
        _freshHost.Dispose();
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("operator", TestSecrets.OperatorPassword, "Operator")]
    [InlineData("viewer", TestSecrets.ViewerPassword, "Viewer")]
    public async Task Login_SeededUser_ReturnsAUsableToken(string userName, string password, string role)
    {
        using var client = _freshHost.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(LoginUrl, new { userName, password }, Ct);

        var body = await response.Content.ReadFromJsonAsync<LoginBody>(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(role, body!.Role);
        Assert.InRange(body.ExpiresAt, DateTime.UtcNow.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/customers", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("operator", "wrong-password")]
    [InlineData("nobody", TestSecrets.OperatorPassword)]
    public async Task Login_WrongCredentials_Returns401InvalidCredentials(string userName, string password)
    {
        using var client = _freshHost.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(LoginUrl, new { userName, password }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("InvalidCredentials", problem.Code);
    }

    [Fact]
    public async Task Login_MissingFields_Returns400()
    {
        using var client = _freshHost.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(LoginUrl, new { }, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(2, problem.Errors!.Count(e => e.Code == "Required"));
    }

    [Fact]
    public async Task Login_SixthAttemptWithinAMinute_Returns429()
    {
        using var client = _freshHost.CreateAnonymousClient();
        var attempt = new { userName = "operator", password = "wrong-password" };
        for (var i = 0; i < 5; i++)
        {
            var allowed = await client.PostAsJsonAsync(LoginUrl, attempt, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var response = await client.PostAsJsonAsync(LoginUrl, attempt, Ct);

        var problem = await CustomerApi.ReadProblemAsync(response);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("TooManyRequests", problem.Code);
        Assert.NotNull(response.Headers.RetryAfter);
    }
}
