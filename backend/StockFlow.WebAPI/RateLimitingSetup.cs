using System.Threading.RateLimiting;

namespace StockFlow.WebAPI;

/// <summary>
/// Request limits per client IP. The global limit applies to every request and stops floods
/// against authenticated endpoints; the stricter "auth" policy applies on top of it to login
/// and password-recovery routes.
/// </summary>
public static class RateLimitingSetup
{
    public const string AuthPolicy = "auth";
    public const string GlobalPermitKey = "RateLimiting:PerClientRequestsPerMinute";
    public const int DefaultGlobalPermitPerMinute = 600;
    public const int AuthPermitPerMinute = 10;

    public static PartitionedRateLimiter<HttpContext> CreateGlobalLimiter(IConfiguration configuration)
    {
        var permit = configuration.GetValue(GlobalPermitKey, DefaultGlobalPermitPerMinute);
        if (permit < 1)
            throw new InvalidOperationException($"{GlobalPermitKey} harus lebih besar dari 0.");

        return PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                ClientKey(context),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    }

    public static RateLimitPartition<string> AuthPartition(HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ClientKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = AuthPermitPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
