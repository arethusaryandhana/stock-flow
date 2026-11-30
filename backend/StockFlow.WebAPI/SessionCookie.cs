namespace StockFlow.WebAPI;

public static class SessionCookie
{
    public const string Name = "stockflow_session";
    private const string CookiePath = "/api";
    public const string SameSiteKey = "SessionCookie:SameSite";

    /// <summary>
    /// Strict by default: the web client and API share a site (same origin in production,
    /// localhost ports in development), so the cookie never needs to travel on cross-site
    /// requests. Set SessionCookie:SameSite to None only when the web client is hosted on a
    /// different site than the API.
    /// </summary>
    public static SameSiteMode GetSameSite(IConfiguration configuration)
    {
        var configured = configuration[SameSiteKey];
        if (string.IsNullOrWhiteSpace(configured))
            return SameSiteMode.Strict;

        return configured.Trim().ToLowerInvariant() switch
        {
            "strict" => SameSiteMode.Strict,
            "lax" => SameSiteMode.Lax,
            "none" => SameSiteMode.None,
            _ => throw new InvalidOperationException($"{SameSiteKey} harus Strict, Lax, atau None.")
        };
    }

    public static CookieOptions CreateOptions(IConfiguration configuration, bool rememberMe)
    {
        var lifetimeMinutes = int.TryParse(configuration["Jwt:LifetimeMinutes"], out var configuredMinutes)
            ? Math.Clamp(configuredMinutes, 5, 480)
            : 480;
        var lifetime = TimeSpan.FromMinutes(lifetimeMinutes);
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = GetSameSite(configuration),
            Path = CookiePath,
            IsEssential = true,
            MaxAge = rememberMe ? lifetime : null,
            Expires = rememberMe ? DateTimeOffset.UtcNow.Add(lifetime) : null
        };
    }

    public static void Clear(HttpContext context) =>
        context.Response.Cookies.Delete(Name, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = GetSameSite(context.RequestServices.GetRequiredService<IConfiguration>()),
            Path = CookiePath,
            IsEssential = true
        });
}
