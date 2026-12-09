using System.Net.Http.Json;
using FinancialTransactionSystem.IntegrationTests.Models;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public static class CustomerApi
{
    public static object Payload(string email = "ayse@example.com", string firstName = "Ayse", string lastName = "Yilmaz")
    {
        return new { firstName, lastName, email };
    }

    public static async Task<CustomerBody> CreateAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/customers", Payload(email));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CustomerBody>())!;
    }

    public static async Task<ProblemBody> ReadProblemAsync(HttpResponseMessage response)
    {
        return (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
    }
}
