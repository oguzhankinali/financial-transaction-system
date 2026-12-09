using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Domain.Entities;

namespace FinancialTransactionSystem.Application.Abstractions;

public interface IAccessTokenService
{
    AccessToken Create(User user);
}
