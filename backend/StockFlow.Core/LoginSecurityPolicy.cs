namespace StockFlow.Core;

public static class LoginSecurityPolicy
{
    /// <summary>
    /// Failed attempts allowed from one client (IP address) for one account before that client
    /// is locked out of that account. Other clients, including the real owner, can still sign in,
    /// so an attacker cannot lock a user out just by knowing their email address.
    /// </summary>
    public const int ClientMaximumFailedAttempts = 5;

    /// <summary>
    /// Account-wide backstop against distributed guessing from many addresses. It is deliberately
    /// much higher than the per-client limit so a single attacker cannot trigger it cheaply.
    /// </summary>
    public const int AccountMaximumFailedAttempts = 50;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
}
