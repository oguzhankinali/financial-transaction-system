using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace FinancialTransactionSystem.Api.Security;

public class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password)
    {
        // The default PasswordHasher never reads the user argument.
        return _hasher.HashPassword(null!, password);
    }

    public bool Verify(User user, string password)
    {
        return _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
}
