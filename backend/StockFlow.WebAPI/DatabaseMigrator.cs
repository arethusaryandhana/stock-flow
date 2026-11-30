using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Services;
using StockFlow.Application.UseCases;
using StockFlow.Core;
using StockFlow.Infrastructure;

namespace StockFlow.WebAPI;

/// <summary>
/// Applies EF migrations and reference data. Used by Development auto-migration and by the
/// explicit <c>migrate</c> release command (<c>dotnet StockFlow.WebAPI.dll migrate</c>).
/// </summary>
public static class DatabaseMigrator
{
    public const string Command = "migrate";
    public const string AdminEmailKey = "Bootstrap:AdminEmail";
    public const string AdminPasswordKey = "Bootstrap:AdminPassword";
    public const string AdminNameKey = "Bootstrap:AdminName";

    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StockFlowDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();

        // Existing installations keep EF's history table in public. Move it before
        // MigrateAsync so changing the history schema does not make EF re-run old migrations.
        await db.Database.ExecuteSqlRawAsync(
            "CREATE SCHEMA IF NOT EXISTS \"identity\"; " +
            "ALTER TABLE IF EXISTS \"public\".\"__EFMigrationsHistory\" SET SCHEMA \"identity\";");
        await db.Database.MigrateAsync();
        await SeedData.Run(db, passwords, configuration.GetValue<bool>("SeedData:Demo"));
        await EnsureInitialAdminAsync(db, passwords, configuration, logger);
    }

    /// <summary>
    /// Creates the first Admin account from Bootstrap settings when no active Admin exists yet.
    /// It never modifies an existing account, so the settings can be removed after the first release.
    /// </summary>
    public static async Task EnsureInitialAdminAsync(
        StockFlowDbContext db,
        IPasswordService passwords,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration[AdminEmailKey]?.Trim().ToLowerInvariant();
        var password = configuration[AdminPasswordKey];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            if (!await db.UsersSet.AnyAsync(user => user.IsActive && user.Role.Name == "Admin"))
                logger.LogWarning(
                    "Belum ada akun Admin aktif. Isi {EmailKey} dan {PasswordKey} lalu jalankan migrate kembali.",
                    AdminEmailKey,
                    AdminPasswordKey);
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || !System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new InvalidOperationException($"{AdminEmailKey} wajib berupa alamat email yang valid.");

        var passwordError = PasswordPolicy.Validate(password);
        if (passwordError is not null)
            throw new InvalidOperationException($"{AdminPasswordKey}: {passwordError}");

        if (await db.UsersSet.AnyAsync(user => user.IsActive && user.Role.Name == "Admin"))
        {
            logger.LogInformation("Akun Admin aktif sudah ada; bootstrap admin dilewati.");
            return;
        }

        if (await db.UsersSet.AnyAsync(user => user.Email == email))
            throw new InvalidOperationException(
                $"Email {email} sudah dipakai akun non-Admin atau nonaktif. Gunakan email lain untuk Admin pertama.");

        var adminRole = await db.Roles.SingleAsync(role => role.Name == "Admin");
        db.UsersSet.Add(new User
        {
            Email = email,
            FullName = string.IsNullOrWhiteSpace(configuration[AdminNameKey])
                ? "Administrator"
                : configuration[AdminNameKey]!.Trim(),
            PasswordHash = passwords.Hash(password!),
            Role = adminRole
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Akun Admin pertama {Email} berhasil dibuat.", email);
    }
}
