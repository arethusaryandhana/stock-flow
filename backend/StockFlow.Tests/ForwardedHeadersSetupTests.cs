using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using StockFlow.WebAPI;

namespace StockFlow.Tests;

public sealed class ForwardedHeadersSetupTests
{
    [Fact]
    public void Disabled_when_no_proxy_is_configured()
    {
        Assert.False(ForwardedHeadersSetup.IsEnabled(Build(new())));
    }

    [Fact]
    public void Configure_trusts_only_configured_networks_and_proxies()
    {
        var configuration = Build(new()
        {
            [ForwardedHeadersSetup.KnownNetworksKey] = "172.28.0.0/16, fd00::/8",
            [ForwardedHeadersSetup.KnownProxiesKey] = "10.0.0.5"
        });
        var options = new ForwardedHeadersOptions();

        ForwardedHeadersSetup.Configure(options, configuration);

        Assert.True(ForwardedHeadersSetup.IsEnabled(configuration));
        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Equal(2, options.KnownNetworks.Count);
        Assert.Contains(options.KnownNetworks, network => network.Contains(IPAddress.Parse("172.28.4.9")));
        Assert.DoesNotContain(options.KnownNetworks, network => network.Contains(IPAddress.Parse("127.0.0.1")));
        Assert.Equal([IPAddress.Parse("10.0.0.5")], options.KnownProxies);
    }

    [Theory]
    [InlineData("172.28.0.0")]
    [InlineData("172.28.0.0/33")]
    [InlineData("not-an-ip/16")]
    public void ParseNetwork_rejects_invalid_cidr(string value)
    {
        Assert.Throws<InvalidOperationException>(() => ForwardedHeadersSetup.ParseNetwork(value));
    }

    private static IConfiguration Build(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
