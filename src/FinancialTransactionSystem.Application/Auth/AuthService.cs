using FinancialTransactionSystem.Application.Abstractions;
using FinancialTransactionSystem.Application.Common;
using FluentValidation;

namespace FinancialTransactionSystem.Application.Auth;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHashService _passwords;
    private readonly IAccessTokenService _tokens;
    private readonly IValidator<LoginRequest> _validator;

    public AuthService(
        IUserRepository users,
        IPasswordHashService passwords,
        IAccessTokenService tokens,
        IValidator<LoginRequest> validator)
    {
        _users = users;
        _passwords = passwords;
        _tokens = tokens;
        _validator = validator;
    }

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<LoginResponse>.Failure(Error.Validation(validation));
        }

        var user = await _users.GetByUserNameAsync(request.UserName.Trim(), cancellationToken);
        if (user is null)
        {
            // Costs as much as verifying, so response time does not reveal whether the user exists.
            _passwords.Hash(request.Password);
            return Result<LoginResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        if (!_passwords.Verify(user, request.Password))
        {
            return Result<LoginResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        var token = _tokens.Create(user);
        return Result<LoginResponse>.Success(
            new LoginResponse(token.Value, token.ExpiresAt, user.Role.ToString()));
    }
}
