using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Api.Security;

public static class UserSeeding
{
    private const string OperatorPasswordKey = "Seed:OperatorPassword";
    private const string ViewerPasswordKey = "Seed:ViewerPassword";

    public static async Task SeedUsersAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<UserSeeder>();

        await seeder.EnsureUserAsync(
            AuthConstants.OperatorUserName, app.Configuration[OperatorPasswordKey], UserRole.Operator, CancellationToken.None);
        await seeder.EnsureUserAsync(
            AuthConstants.ViewerUserName, app.Configuration[ViewerPasswordKey], UserRole.Viewer, CancellationToken.None);
    }
}
