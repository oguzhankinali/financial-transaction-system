using FinancialTransactionSystem.Application.Common;

namespace FinancialTransactionSystem.Application.Auth;

public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}
