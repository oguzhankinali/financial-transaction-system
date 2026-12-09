using System.Security.Cryptography;

namespace FinancialTransactionSystem.IntegrationTests.Infrastructure;

public static class TestSecrets
{
    public const string OperatorPassword = "test-operator-password";
    public const string ViewerPassword = "test-viewer-password";

    public static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
}
