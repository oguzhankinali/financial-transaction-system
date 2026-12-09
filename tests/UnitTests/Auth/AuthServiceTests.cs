using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.UnitTests.Auth.Fakes;

namespace FinancialTransactionSystem.UnitTests.Auth;

public class AuthServiceTests
{
    private readonly FakePasswordHashService _passwords = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        var users = new FakeUserRepository();
        users.Add(User.Create("operator", "hashed:correct", UserRole.Operator));
        _service = new AuthService(users, _passwords, new FakeAccessTokenService(), new LoginRequestValidator());
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsTokenAndRole()
    {
        var result = await _service.LoginAsync(new LoginRequest(" operator ", "correct"), CancellationToken.None);

        Assert.Equal("token-for-operator", result.Value!.AccessToken);
        Assert.Equal(FakeAccessTokenService.ExpiresAt, result.Value.ExpiresAt);
        Assert.Equal("Operator", result.Value.Role);
    }

    [Theory]
    [InlineData("operator", "wrong")]
    [InlineData("nobody", "correct")]
    public async Task Login_WrongCredentials_ReturnsTheSameError(string userName, string password)
    {
        var result = await _service.LoginAsync(new LoginRequest(userName, password), CancellationToken.None);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task Login_UnknownUser_StillDoesPasswordHashingWork()
    {
        await _service.LoginAsync(new LoginRequest("nobody", "correct"), CancellationToken.None);

        Assert.Equal(1, _passwords.HashCount);
    }

    [Fact]
    public async Task Login_MissingValues_ReturnsValidationError()
    {
        var result = await _service.LoginAsync(new LoginRequest(null!, ""), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(2, result.Error.FieldErrors!.Count(e => e.Code == ErrorCodes.Required));
    }

    [Fact]
    public async Task Login_TooLongPassword_IsRejectedBeforeHashing()
    {
        var password = new string('a', AuthConstants.MaxPasswordLength + 1);

        var result = await _service.LoginAsync(new LoginRequest("operator", password), CancellationToken.None);

        Assert.Equal(ErrorCodes.MaxLength, Assert.Single(result.Error!.FieldErrors!).Code);
    }
}
