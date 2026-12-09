using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IPasswordHashService
{
    string Hash(string password);

    bool Verify(User user, string password);
}
