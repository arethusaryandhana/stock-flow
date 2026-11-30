using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using StockFlow.WebAPI;

namespace StockFlow.Tests;

public sealed class RateLimitingSetupTests
{
    [Fact]
    public void Global_limiter_rejects_a_client_over_its_limit_without_affecting_others()
    {
        using var limiter = RateLimitingSetup.CreateGlobalLimiter(Build("3"));
        var flooding = Context("203.0.113.10");

        for (var request = 0; request < 3; request++)
            Assert.True(limiter.AttemptAcquire(flooding).IsAcquired);

        Assert.False(limiter.AttemptAcquire(flooding).IsAcquired);
        Assert.True(limiter.AttemptAcquire(Context("198.51.100.7")).IsAcquired);
    }

    [Fact]
    public void Global_limiter_uses_the_default_when_not_configured()
    {
        using var limiter = RateLimitingSetup.CreateGlobalLimiter(Build(null));
        var client = Context("203.0.113.10");

        for (var request = 0; request < RateLimitingSetup.DefaultGlobalPermitPerMinute; request++)
            Assert.True(limiter.AttemptAcquire(client).IsAcquired);
        Assert.False(limiter.AttemptAcquire(client).IsAcquired);
    }

    [Fact]
    public void Global_limiter_rejects_invalid_configuration()
    {
        Assert.Throws<InvalidOperationException>(() => RateLimitingSetup.CreateGlobalLimiter(Build("0")));
    }

    private static DefaultHttpContext Context(string ip)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return context;
    }

    private static IConfiguration Build(string? permit) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [RateLimitingSetup.GlobalPermitKey] = permit })
            .Build();
}
