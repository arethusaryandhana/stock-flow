using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using AspNetIPNetwork = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace StockFlow.WebAPI;

/// <summary>
/// Trusts X-Forwarded-For/Proto only from explicitly configured reverse proxies, so rate limiting,
/// login lockout logging, and the request scheme use the real client instead of the proxy.
/// </summary>
public static class ForwardedHeadersSetup
{
    public const string KnownNetworksKey = "ForwardedHeaders:KnownNetworks";
    public const string KnownProxiesKey = "ForwardedHeaders:KnownProxies";

    public static bool IsEnabled(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[KnownNetworksKey]) ||
        !string.IsNullOrWhiteSpace(configuration[KnownProxiesKey]);

    public static void Configure(ForwardedHeadersOptions options, IConfiguration configuration)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();

        foreach (var network in Split(configuration[KnownNetworksKey]))
            options.KnownNetworks.Add(ParseNetwork(network));

        foreach (var proxy in Split(configuration[KnownProxiesKey]))
        {
            if (!IPAddress.TryParse(proxy, out var address))
                throw new InvalidOperationException($"{KnownProxiesKey} berisi alamat IP tidak valid: '{proxy}'.");
            options.KnownProxies.Add(address);
        }
    }

    public static AspNetIPNetwork ParseNetwork(string value)
    {
        var parts = value.Split('/', 2);
        if (parts.Length == 2 &&
            IPAddress.TryParse(parts[0], out var prefix) &&
            int.TryParse(parts[1], out var length) &&
            length >= 0 &&
            length <= (prefix.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? 128 : 32))
        {
            return new AspNetIPNetwork(prefix, length);
        }

        throw new InvalidOperationException(
            $"{KnownNetworksKey} harus berupa daftar CIDR, misalnya 172.28.0.0/16. Nilai tidak valid: '{value}'.");
    }

    private static IEnumerable<string> Split(string? value) =>
        (value ?? string.Empty)
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
