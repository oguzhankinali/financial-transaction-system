using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.UnitTests.Auth.Fakes;

public class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = new();

    public void Add(User user)
    {
        Users.Add(user);
    }

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        return Task.FromResult(Users.FirstOrDefault(u => u.UserName == userName));
    }
}
