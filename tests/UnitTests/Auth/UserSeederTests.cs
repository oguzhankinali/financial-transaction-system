using FinancialTransactionSystem.Application.Auth;
using FinancialTransactionSystem.Application.Constants;
using FinancialTransactionSystem.Domain.Entities;
using FinancialTransactionSystem.Domain.Enums;
using FinancialTransactionSystem.UnitTests.Auth.Fakes;
using FinancialTransactionSystem.UnitTests.Customers.Fakes;

namespace FinancialTransactionSystem.UnitTests.Auth;

public class UserSeederTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly UserSeeder _seeder;

    public UserSeederTests()
    {
        _seeder = new UserSeeder(_users, _unitOfWork, new FakePasswordHashService());
    }

    [Fact]
    public async Task EnsureUser_Missing_CreatesItWithHashedPassword()
    {
        await _seeder.EnsureUserAsync("viewer", "long-enough-secret", UserRole.Viewer, CancellationToken.None);

        var user = Assert.Single(_users.Users);
        Assert.Equal("hashed:long-enough-secret", user.PasswordHash);
        Assert.Equal(UserRole.Viewer, user.Role);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("another-password")]
    [InlineData(null)]
    public async Task EnsureUser_Existing_LeavesItUnchanged(string? password)
    {
        _users.Add(User.Create("viewer", "original-hash", UserRole.Viewer));

        await _seeder.EnsureUserAsync("viewer", password, UserRole.Operator, CancellationToken.None);

        var user = Assert.Single(_users.Users);
        Assert.Equal("original-hash", user.PasswordHash);
        Assert.Equal(UserRole.Viewer, user.Role);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("              ")]
    [InlineData("eleven-char")]
    public async Task EnsureUser_MissingWithUnacceptablePassword_Throws(string? password)
    {
        await AssertRejectedAsync(password);
    }

    [Fact]
    public async Task EnsureUser_PasswordLongerThanLoginAllows_Throws()
    {
        await AssertRejectedAsync(new string('a', AuthConstants.MaxPasswordLength + 1));
    }

    private async Task AssertRejectedAsync(string? password)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _seeder.EnsureUserAsync("viewer", password, UserRole.Viewer, CancellationToken.None));

        Assert.Empty(_users.Users);
    }
}
