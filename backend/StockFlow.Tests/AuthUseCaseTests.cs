using StockFlow.Application.Abstractions.Repositories;
using StockFlow.Application.Abstractions.Services;
using StockFlow.Application.Models;
using StockFlow.Application.UseCases;
using StockFlow.Core;

namespace StockFlow.Tests;

public sealed class AuthUseCaseTests
{
    private const string Client = "203.0.113.10";
    private const string OtherClient = "198.51.100.7";

    [Fact]
    public async Task Login_CreatesTokenForValidCredentials()
    {
        var user = CreateUser("OldStockFlow123!");
        var tokenService = new StubTokenService();
        var useCase = CreateUseCase(new StubUserRepository(user), user.Id, tokenService);

        var result = await useCase.LoginAsync(
            new LoginRequest(user.Email, "OldStockFlow123!"),
            Client,
            CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(1, tokenService.CreateCalls);
    }

    [Fact]
    public async Task Login_SpendsHashingWorkForUnknownEmail()
    {
        var user = CreateUser("OldStockFlow123!");
        var passwords = new StubPasswordService();
        var useCase = CreateUseCase(new StubUserRepository(user), user.Id, passwordService: passwords);

        var result = await useCase.LoginAsync(
            new LoginRequest("nobody@stockflow.local", "whatever"), Client, CancellationToken.None);

        Assert.Equal(401, result.StatusCode);
        Assert.Equal(1, passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task Login_RecordsFailedPasswordAttempts()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.LoginAsync(
            new LoginRequest(user.Email, "incorrect"),
            Client,
            CancellationToken.None);

        Assert.Equal(401, result.StatusCode);
        Assert.Equal(1, user.FailedLoginAttempts);
        Assert.Equal(1, users.RecordFailedLoginCalls);
    }

    [Fact]
    public async Task Login_LocksOnlyTheFailingClientAfterClientMaximum()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var tokens = new StubTokenService();
        var useCase = CreateUseCase(users, user.Id, tokens);

        for (var attempt = 0; attempt < LoginSecurityPolicy.ClientMaximumFailedAttempts; attempt++)
        {
            var failed = await useCase.LoginAsync(new LoginRequest(user.Email, "incorrect"), Client, CancellationToken.None);
            Assert.Equal(401, failed.StatusCode);
        }

        // The attacking client is locked out, even with the right password...
        var attacker = await useCase.LoginAsync(new LoginRequest(user.Email, "OldStockFlow123!"), Client, CancellationToken.None);
        Assert.Equal(401, attacker.StatusCode);
        Assert.Null(user.LoginLockoutEnd);

        // ...but the real owner on another address can still sign in.
        var owner = await useCase.LoginAsync(new LoginRequest(user.Email, "OldStockFlow123!"), OtherClient, CancellationToken.None);
        Assert.Equal(200, owner.StatusCode);
        Assert.Equal(1, tokens.CreateCalls);
    }

    [Fact]
    public async Task Login_LocksAccountAfterAccountMaximumAcrossClients()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        for (var attempt = 0; attempt < LoginSecurityPolicy.AccountMaximumFailedAttempts; attempt++)
            await useCase.LoginAsync(new LoginRequest(user.Email, "incorrect"), $"10.0.0.{attempt}", CancellationToken.None);

        Assert.NotNull(user.LoginLockoutEnd);
        var result = await useCase.LoginAsync(new LoginRequest(user.Email, "OldStockFlow123!"), OtherClient, CancellationToken.None);
        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task Login_DoesNotVerifyOrIssueTokenWhileAccountIsLocked()
    {
        var user = CreateUser("OldStockFlow123!");
        user.LoginLockoutEnd = DateTime.UtcNow.AddMinutes(5);
        var users = new StubUserRepository(user);
        var tokens = new StubTokenService();
        var useCase = CreateUseCase(users, user.Id, tokens);

        var result = await useCase.LoginAsync(
            new LoginRequest(user.Email, "OldStockFlow123!"),
            Client,
            CancellationToken.None);

        Assert.Equal(401, result.StatusCode);
        Assert.Equal(0, tokens.CreateCalls);
        Assert.Equal(0, users.RecordFailedLoginCalls);
    }

    [Fact]
    public async Task Login_ResetsFailedAttemptsAfterSuccessfulAuthentication()
    {
        var user = CreateUser("OldStockFlow123!");
        user.FailedLoginAttempts = 2;
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.LoginAsync(
            new LoginRequest(user.Email, "OldStockFlow123!"),
            Client,
            CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LoginLockoutEnd);
        Assert.Equal(1, users.ResetFailedLoginCalls);
    }

    [Fact]
    public async Task GetProfile_ReturnsCurrentAccountDetails()
    {
        var user = CreateUser("OldStockFlow123!");
        var useCase = CreateUseCase(new StubUserRepository(user), user.Id);

        var result = await useCase.GetProfileAsync(CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(user.FullName, result.Data?.FullName);
        Assert.Equal(user.Email, result.Data?.Email);
        Assert.Equal("Admin", result.Data?.Role);
    }

    [Fact]
    public async Task UpdateProfile_NormalizesDetailsAndVerifiesEmailChange()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.UpdateProfileAsync(
            new UpdateAccountProfileRequest(
                "  Demo   Administrator  ",
                "NEW.ADMIN@STOCKFLOW.LOCAL ",
                "OldStockFlow123!"),
            CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal("Demo Administrator", user.FullName);
        Assert.Equal("new.admin@stockflow.local", user.Email);
        Assert.Equal(1, users.SaveCalls);
    }

    [Fact]
    public async Task UpdateProfile_RejectsEmailChangeWithoutValidPassword()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.UpdateProfileAsync(
            new UpdateAccountProfileRequest("Admin", "new@stockflow.local", "incorrect"),
            CancellationToken.None);

        Assert.Equal(400, result.StatusCode);
        Assert.Equal("admin@stockflow.local", user.Email);
        Assert.Equal(0, users.SaveCalls);
    }

    [Fact]
    public async Task UpdateProfile_RejectsEmailOwnedByAnotherAccount()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user) { OtherUserEmail = "staff@stockflow.local" };
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.UpdateProfileAsync(
            new UpdateAccountProfileRequest("Admin", "staff@stockflow.local", "OldStockFlow123!"),
            CancellationToken.None);

        Assert.Equal(409, result.StatusCode);
        Assert.Equal(0, users.SaveCalls);
    }

    [Fact]
    public async Task ChangePassword_IncrementsTokenVersionAndInvalidatesResetTokens()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.ChangePasswordAsync(
            new ChangePasswordRequest("OldStockFlow123!", "NewStockFlow456!"),
            CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(1, user.TokenVersion);
        Assert.Equal("hash:NewStockFlow456!", user.PasswordHash);
        Assert.Equal(1, users.InvalidateCalls);
        Assert.Equal(1, users.SaveCalls);
    }

    [Fact]
    public async Task ChangePassword_RejectsReusingCurrentPassword()
    {
        var user = CreateUser("SameStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.ChangePasswordAsync(
            new ChangePasswordRequest("SameStockFlow123!", "SameStockFlow123!"),
            CancellationToken.None);

        Assert.Equal(400, result.StatusCode);
        Assert.Equal(0, user.TokenVersion);
        Assert.Equal(0, users.SaveCalls);
    }

    [Fact]
    public async Task RevokeAllSessions_IncrementsTokenVersion()
    {
        var user = CreateUser("OldStockFlow123!");
        var users = new StubUserRepository(user);
        var useCase = CreateUseCase(users, user.Id);

        var result = await useCase.RevokeAllSessionsAsync(CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(1, user.TokenVersion);
        Assert.Equal(1, users.SaveCalls);
    }

    private static AuthUseCase CreateUseCase(
        StubUserRepository users,
        Guid currentUserId,
        StubTokenService? tokenService = null,
        StubPasswordService? passwordService = null) =>
        new(
            users,
            passwordService ?? new StubPasswordService(),
            tokenService ?? new StubTokenService(),
            new StubResetTokenService(),
            new StubPasswordResetEmailSender(),
            new StubCurrentUserService(currentUserId));

    private static User CreateUser(string password) => new()
    {
        Email = "admin@stockflow.local",
        FullName = "Admin",
        PasswordHash = $"hash:{password}",
        Role = new Role { Name = "Admin" }
    };

    private sealed class StubUserRepository(User user) : IUserRepository
    {
        public string? OtherUserEmail { get; init; }
        public int InvalidateCalls { get; private set; }
        public int SaveCalls { get; private set; }
        public int RecordFailedLoginCalls { get; private set; }
        public int ResetFailedLoginCalls { get; private set; }

        public Task<User?> GetActiveByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult<User?>(user.Email == email ? user : null);

        private readonly Dictionary<string, (int Attempts, DateTime? LockoutEnd)> clients = [];

        public Task<DateTime?> GetClientLockoutEndAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(clients.TryGetValue(clientKey, out var state) ? state.LockoutEnd : null);

        public Task RecordFailedLoginAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default)
        {
            RecordFailedLoginCalls++;
            var attempts = clients.TryGetValue(clientKey, out var state) ? state.Attempts + 1 : 1;
            clients[clientKey] = (attempts, attempts >= LoginSecurityPolicy.ClientMaximumFailedAttempts
                ? DateTime.UtcNow.Add(LoginSecurityPolicy.LockoutDuration)
                : null);

            if (user.LoginLockoutEnd > DateTime.UtcNow)
                return Task.CompletedTask;

            user.FailedLoginAttempts = user.LoginLockoutEnd is not null
                ? 1
                : user.FailedLoginAttempts + 1;
            user.LoginLockoutEnd = user.FailedLoginAttempts >= LoginSecurityPolicy.AccountMaximumFailedAttempts
                ? DateTime.UtcNow.Add(LoginSecurityPolicy.LockoutDuration)
                : null;
            return Task.CompletedTask;
        }

        public Task ResetFailedLoginsAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default)
        {
            ResetFailedLoginCalls++;
            clients.Remove(clientKey);
            user.FailedLoginAttempts = 0;
            user.LoginLockoutEnd = null;
            return Task.CompletedTask;
        }

        public Task<User?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<User?>(user.Id == id ? user : null);

        public Task<bool> EmailExistsForOtherUserAsync(
            string email,
            Guid userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Equals(email, OtherUserEmail, StringComparison.OrdinalIgnoreCase));

        public Task<PasswordResetToken?> GetPasswordResetTokenAsync(
            string tokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult<PasswordResetToken?>(null);

        public Task<bool> ConsumePasswordResetTokenAsync(
            Guid tokenId,
            string newPasswordHash,
            CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task InvalidatePasswordResetTokensAsync(
            Guid userId, CancellationToken cancellationToken = default)
        {
            InvalidateCalls++;
            return Task.CompletedTask;
        }

        public Task AddPasswordResetTokenAsync(
            PasswordResetToken token, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class StubPasswordService : IPasswordService
    {
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string hash) => hash == $"hash:{password}";
        public int DummyVerifyCalls { get; private set; }
        public void VerifyAgainstDummy(string password) => DummyVerifyCalls++;
    }

    private sealed class StubTokenService : ITokenService
    {
        public int CreateCalls { get; private set; }

        public string Create(User user)
        {
            CreateCalls++;
            return "token";
        }
    }

    private sealed class StubResetTokenService : IPasswordResetTokenService
    {
        public string Generate() => "token";
        public string Hash(string token) => $"hash:{token}";
    }

    private sealed class StubPasswordResetEmailSender : IPasswordResetEmailSender
    {
        public bool IsConfigured => true;

        public Task<bool> SendAsync(
            string email,
            string fullName,
            string token,
            CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class StubCurrentUserService(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
    }
}
