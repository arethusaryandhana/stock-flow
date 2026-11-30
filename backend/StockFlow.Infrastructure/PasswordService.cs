using StockFlow.Application.Abstractions.Services;

namespace StockFlow.Infrastructure;

public sealed class PasswordService : IPasswordService
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);

    // Same default work factor as Hash(), generated once from a random secret nobody knows.
    private static readonly Lazy<string> DummyHash = new(() =>
        BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(
            System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))));

    public void VerifyAgainstDummy(string password) => BCrypt.Net.BCrypt.Verify(password, DummyHash.Value);
}
