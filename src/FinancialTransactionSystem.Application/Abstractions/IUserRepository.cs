using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IUserRepository
{
    void Add(User user);

    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken);
}
