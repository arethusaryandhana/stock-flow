namespace StockFlow.WebAPI;

/// <summary>
/// Public demo installation: every visitor shares the same demo accounts, so actions that would
/// lock other visitors out (credentials, sessions, users, roles) are refused. Business data stays
/// editable and is restored by the scheduled demo reset.
/// </summary>
public static class DemoMode
{
    public const string EnabledKey = "Demo:Enabled";

    public const string BlockedMessage =
        "Fitur ini dinonaktifkan di demo publik agar akun demo tetap bisa dipakai semua pengunjung.";

    private static readonly (string Method, string Path)[] BlockedRoutes =
    [
        (HttpMethods.Post, "/api/auth/forgot-password"),
        (HttpMethods.Post, "/api/auth/reset-password"),
        (HttpMethods.Post, "/api/auth/change-password"),
        (HttpMethods.Put, "/api/auth/profile"),
        (HttpMethods.Post, "/api/auth/logout-all")
    ];

    /// <summary>Every change under these paths is refused; reading them stays allowed.</summary>
    private static readonly string[] ReadOnlyAreas = ["/api/users", "/api/access"];

    public static bool IsEnabled(IConfiguration configuration) => configuration.GetValue<bool>(EnabledKey);

    public static bool IsBlocked(string method, PathString path)
    {
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method))
            return false;

        foreach (var area in ReadOnlyAreas)
        {
            if (path.StartsWithSegments(area, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        var normalizedPath = (path.Value ?? "").TrimEnd('/');
        return BlockedRoutes.Any(route =>
            HttpMethods.Equals(method, route.Method) &&
            string.Equals(normalizedPath, route.Path, StringComparison.OrdinalIgnoreCase));
    }
}
