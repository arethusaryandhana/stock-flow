using StockFlow.Core;

namespace StockFlow.Application.Abstractions.Services;

public interface ICurrentUserService
{
    Guid? UserId { get; }
}

public interface ITokenService
{
    string Create(User user);
}

public interface ISessionTokenRevocationService
{
    Task RevokeAsync(string tokenId, DateTime expiresAt, CancellationToken cancellationToken = default);

    Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default);
}

public interface IPasswordService
{
    string Hash(string password);

    bool Verify(string password, string hash);

    /// <summary>
    /// Spends the same work as <see cref="Verify"/> against a throwaway hash and always fails.
    /// Used when there is no account to check, so response time does not reveal whether it exists.
    /// </summary>
    void VerifyAgainstDummy(string password);
}

public interface IPasswordResetTokenService
{
    string Generate();

    string Hash(string token);
}

public interface IPasswordResetEmailSender
{
    bool IsConfigured { get; }

    Task<bool> SendAsync(string email, string fullName, string token, CancellationToken cancellationToken = default);
}
