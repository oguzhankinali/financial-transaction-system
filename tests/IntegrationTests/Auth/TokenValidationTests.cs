using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using FinancialTransactionSystem.IntegrationTests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FinancialTransactionSystem.IntegrationTests.Auth;

public class TokenValidationTests : IntegrationTestBase
{
    private const string Issuer = "financial-transaction-system";
    private const string Audience = "financial-transaction-system-clients";

    public TokenValidationTests(ApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CorrectlySignedToken_IsAccepted()
    {
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(CreateToken(ValidDescriptor())));
    }

    [Fact]
    public async Task TokenSignedWithAnotherKey_Returns401()
    {
        var descriptor = ValidDescriptor();
        descriptor.SigningCredentials = Sign(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(CreateToken(descriptor)));
    }

    [Fact]
    public async Task UnsignedToken_Returns401()
    {
        var descriptor = ValidDescriptor();
        descriptor.SigningCredentials = null;

        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(CreateToken(descriptor)));
    }

    [Fact]
    public async Task ExpiredToken_Returns401()
    {
        var descriptor = ValidDescriptor();
        descriptor.IssuedAt = DateTime.UtcNow.AddHours(-2);
        descriptor.NotBefore = DateTime.UtcNow.AddHours(-2);
        descriptor.Expires = DateTime.UtcNow.AddHours(-1);

        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(CreateToken(descriptor)));
    }

    [Fact]
    public async Task WrongIssuer_Returns401()
    {
        var descriptor = ValidDescriptor();
        descriptor.Issuer = "someone-else";

        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(CreateToken(descriptor)));
    }

    [Fact]
    public async Task WrongAudience_Returns401()
    {
        var descriptor = ValidDescriptor();
        descriptor.Audience = "someone-else";

        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(CreateToken(descriptor)));
    }

    private static SecurityTokenDescriptor ValidDescriptor()
    {
        return new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Expires = DateTime.UtcNow.AddMinutes(10),
            Subject = new ClaimsIdentity([new Claim("role", "Operator")]),
            SigningCredentials = Sign(TestSecrets.SigningKey)
        };
    }

    private static SigningCredentials Sign(string base64Key)
    {
        return new SigningCredentials(
            new SymmetricSecurityKey(Convert.FromBase64String(base64Key)), SecurityAlgorithms.HmacSha256);
    }

    private static string CreateToken(SecurityTokenDescriptor descriptor)
    {
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    private async Task<HttpStatusCode> GetStatusAsync(string token)
    {
        using var client = Factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return (await client.GetAsync("/api/customers", Ct)).StatusCode;
    }
}
