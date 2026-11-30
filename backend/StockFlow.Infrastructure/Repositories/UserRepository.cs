using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Repositories;
using StockFlow.Core;

namespace StockFlow.Infrastructure.Repositories;

public sealed class UserRepository(StockFlowDbContext db) : IUserRepository
{
    public async Task<DateTime?> GetClientLockoutEndAsync(
        Guid userId,
        string clientKey,
        CancellationToken cancellationToken = default)
    {
        var lockoutEnds = await db.Database.SqlQuery<DateTime?>($"""
            SELECT lockout_end AS "Value"
            FROM identity.login_failures
            WHERE user_id = {userId} AND client_key = {clientKey}
            """).ToListAsync(cancellationToken);
        return lockoutEnds.FirstOrDefault();
    }

    public async Task RecordFailedLoginAsync(
        Guid userId,
        string clientKey,
        CancellationToken cancellationToken = default)
    {
        var clientMaximum = LoginSecurityPolicy.ClientMaximumFailedAttempts;
        var accountMaximum = LoginSecurityPolicy.AccountMaximumFailedAttempts;
        var lockoutMinutes = (int)LoginSecurityPolicy.LockoutDuration.TotalMinutes;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Per-client counter: a count restarts after an expired lockout or after a quiet
        // period as long as the lockout, so occasional typos never add up to a lockout.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO identity.login_failures AS f
                (user_id, client_key, failed_attempts, lockout_end, updated_at)
            VALUES ({userId}, {clientKey}, 1,
                CASE WHEN 1 >= {clientMaximum} THEN NOW() + ({lockoutMinutes} * INTERVAL '1 minute') END,
                NOW())
            ON CONFLICT (user_id, client_key) DO UPDATE
            SET failed_attempts = CASE
                    WHEN f.lockout_end IS NOT NULL OR f.updated_at <= NOW() - ({lockoutMinutes} * INTERVAL '1 minute') THEN 1
                    ELSE f.failed_attempts + 1
                END,
                lockout_end = CASE
                    WHEN (CASE
                            WHEN f.lockout_end IS NOT NULL OR f.updated_at <= NOW() - ({lockoutMinutes} * INTERVAL '1 minute') THEN 1
                            ELSE f.failed_attempts + 1
                          END) >= {clientMaximum}
                    THEN NOW() + ({lockoutMinutes} * INTERVAL '1 minute')
                    ELSE NULL
                END,
                updated_at = NOW()
            WHERE f.lockout_end IS NULL OR f.lockout_end <= NOW()
            """, cancellationToken);

        // Account-wide backstop with a much higher threshold.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE identity.users
            SET failed_login_attempts = CASE
                    WHEN login_lockout_end IS NOT NULL AND login_lockout_end <= NOW() THEN 1
                    ELSE failed_login_attempts + 1
                END,
                login_lockout_end = CASE
                    WHEN (CASE
                            WHEN login_lockout_end IS NOT NULL AND login_lockout_end <= NOW() THEN 1
                            ELSE failed_login_attempts + 1
                          END) >= {accountMaximum}
                    THEN NOW() + ({lockoutMinutes} * INTERVAL '1 minute')
                    ELSE NULL
                END
            WHERE id = {userId}
              AND (login_lockout_end IS NULL OR login_lockout_end <= NOW())
            """, cancellationToken);

        // Keep the table small: rows untouched for a day carry no lockout state any more.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM identity.login_failures WHERE updated_at < NOW() - INTERVAL '1 day'
            """, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ResetFailedLoginsAsync(
        Guid userId,
        string clientKey,
        CancellationToken cancellationToken = default)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM identity.login_failures
            WHERE user_id = {userId} AND client_key = {clientKey}
            """, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE identity.users
            SET failed_login_attempts = 0,
                login_lockout_end = NULL
            WHERE id = {userId}
              AND (failed_login_attempts <> 0 OR login_lockout_end IS NOT NULL)
            """, cancellationToken);
    }

    public Task<User?> GetActiveByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        return db.UsersSet
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Email == email && user.IsActive && user.Role.IsActive, cancellationToken);
    }

    public Task<User?> GetActiveByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        db.UsersSet
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Id == id && user.IsActive && user.Role.IsActive, cancellationToken);

    public Task<bool> EmailExistsForOtherUserAsync(
        string email,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        db.UsersSet.AnyAsync(user => user.Email == email && user.Id != userId, cancellationToken);

    public Task<PasswordResetToken?> GetPasswordResetTokenAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        return db.PasswordResetTokens
            .AsNoTracking()
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<bool> ConsumePasswordResetTokenAsync(
        Guid tokenId,
        string newPasswordHash,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM identity.password_reset_tokens WHERE id = {tokenId} FOR UPDATE",
            cancellationToken);

        var resetToken = await db.PasswordResetTokens
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.Id == tokenId, cancellationToken);
        var now = DateTime.UtcNow;
        if (resetToken is null || resetToken.UsedAt is not null || resetToken.ExpiresAt <= now || !resetToken.User.IsActive)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        resetToken.User.PasswordHash = newPasswordHash;
        resetToken.User.TokenVersion++;
        resetToken.User.FailedLoginAttempts = 0;
        resetToken.User.LoginLockoutEnd = null;
        resetToken.UsedAt = now;
        await InvalidatePasswordResetTokensAsync(resetToken.UserId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task InvalidatePasswordResetTokensAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var activeTokens = await db.PasswordResetTokens
            .Where(token => token.UserId == userId && token.UsedAt == null && token.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
            token.UsedAt = DateTime.UtcNow;
    }

    public Task AddPasswordResetTokenAsync(
        PasswordResetToken token,
        CancellationToken cancellationToken = default) =>
        db.PasswordResetTokens.AddAsync(token, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
