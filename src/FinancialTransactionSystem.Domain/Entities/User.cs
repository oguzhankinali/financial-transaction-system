using FinancialTransactionSystem.Domain.Enums;

namespace FinancialTransactionSystem.Domain.Entities;

public class User
{
    private User()
    {
    }

    public long Id { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    public static User Create(string userName, string passwordHash, UserRole role)
    {
        return new User
        {
            UserName = userName.Trim(),
            PasswordHash = passwordHash,
            Role = role
        };
    }
}
