using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Application.Auth;

public class UserSeeder
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHashService _passwords;

    public UserSeeder(IUserRepository users, IUnitOfWork unitOfWork, IPasswordHashService passwords)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _passwords = passwords;
    }

    public async Task EnsureUserAsync(
        string userName, string? password, UserRole role, CancellationToken cancellationToken)
    {
        if (await _users.GetByUserNameAsync(userName, cancellationToken) is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(password)
            || password.Length < AuthConstants.MinSeedPasswordLength
            || password.Length > AuthConstants.MaxPasswordLength)
        {
            throw new InvalidOperationException(
                $"The seed password for the user '{userName}' must be {AuthConstants.MinSeedPasswordLength} to {AuthConstants.MaxPasswordLength} characters.");
        }

        _users.Add(User.Create(userName, _passwords.Hash(password), role));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
