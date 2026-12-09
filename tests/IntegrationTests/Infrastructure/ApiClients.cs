using System.Net.Http.Headers;
using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public static class ApiClients
{
    public static HttpClient CreateAnonymousClient(this WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public static HttpClient CreateApiClient(
        this WebApplicationFactory<Program> factory, UserRole role = UserRole.Operator)
    {
        var client = factory.CreateAnonymousClient();
        var user = User.Create($"test-{role}", "unused", role);
        var token = factory.Services.GetRequiredService<IAccessTokenService>().Create(user);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        return client;
    }
}
