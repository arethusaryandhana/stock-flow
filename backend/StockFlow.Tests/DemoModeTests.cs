using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using StockFlow.Infrastructure;
using StockFlow.WebAPI;
using StockFlow.WebAPI.Endpoints;

namespace StockFlow.Tests;

public sealed class DemoModeTests
{
    [Theory]
    [InlineData("POST", "/api/auth/change-password")]
    [InlineData("POST", "/api/auth/forgot-password")]
    [InlineData("POST", "/api/auth/reset-password")]
    [InlineData("POST", "/api/auth/logout-all")]
    [InlineData("PUT", "/api/auth/profile")]
    [InlineData("put", "/API/Auth/Profile/")]
    [InlineData("POST", "/api/users")]
    [InlineData("PUT", "/api/users/7d7f3a4e-0f61-4c53-9a5e-1f0b2d3c4e5f")]
    [InlineData("POST", "/api/access/roles")]
    [InlineData("PUT", "/api/access/roles/7d7f3a4e-0f61-4c53-9a5e-1f0b2d3c4e5f/permissions")]
    public void IsBlocked_refuses_changes_that_would_lock_out_other_visitors(string method, string path)
    {
        Assert.True(DemoMode.IsBlocked(method, new PathString(path)));
    }

    [Theory]
    [InlineData("POST", "/api/auth/login")]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("GET", "/api/users")]
    [InlineData("GET", "/api/access/roles")]
    [InlineData("POST", "/api/purchase-orders")]
    [InlineData("PATCH", "/api/sales-orders/7d7f3a4e-0f61-4c53-9a5e-1f0b2d3c4e5f/status")]
    [InlineData("PUT", "/api/company-profile")]
    [InlineData("POST", "/api/users-export")]
    public void IsBlocked_keeps_business_features_usable(string method, string path)
    {
        Assert.False(DemoMode.IsBlocked(method, new PathString(path)));
    }

    [Fact]
    public async Task Every_account_user_and_role_mutation_route_is_blocked()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] =
            "Host=localhost;Database=stockflow_endpoint_metadata_tests;Username=unused;Password=unused";
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddAuthorization();
        builder.Services.AddStockFlowEndpoints();

        await using var app = builder.Build();
        app.MapStockFlowEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => (Method: method, Path: Concrete(endpoint.RoutePattern.RawText!))))
            .ToArray();

        string[] lockoutRoutes =
        [
            "POST /api/auth/change-password",
            "POST /api/auth/forgot-password",
            "POST /api/auth/reset-password",
            "POST /api/auth/logout-all",
            "PUT /api/auth/profile"
        ];
        var blocked = routes
            .Where(route => DemoMode.IsBlocked(route.Method, new PathString(route.Path)))
            .Select(route => $"{route.Method} {route.Path}")
            .ToHashSet();

        // Guards against a renamed route silently escaping the demo lock.
        foreach (var route in lockoutRoutes)
            Assert.Contains(route, blocked);

        foreach (var route in routes.Where(route =>
                     !HttpMethods.IsGet(route.Method) &&
                     (route.Path.StartsWith("/api/users", StringComparison.Ordinal) ||
                      route.Path.StartsWith("/api/access", StringComparison.Ordinal))))
            Assert.Contains($"{route.Method} {route.Path}", blocked);

        Assert.DoesNotContain(blocked, route =>
            route.StartsWith("POST /api/auth/login", StringComparison.Ordinal) ||
            route.Contains("/api/purchase-orders", StringComparison.Ordinal) ||
            route.Contains("/api/sales-orders", StringComparison.Ordinal));
    }

    [Fact]
    public void Guard_allows_demo_data_outside_development_only_with_demo_mode()
    {
        var production = new TestHostEnvironment();

        Assert.Throws<InvalidOperationException>(() => RuntimeConfigurationGuard.Validate(
            production, Configuration(("SeedData:Demo", "true"))));
        RuntimeConfigurationGuard.Validate(
            production, Configuration(("SeedData:Demo", "true"), (DemoMode.EnabledKey, "true")));
    }

    [Fact]
    public void Guard_still_rejects_reset_token_exposure_in_demo_mode()
    {
        Assert.Throws<InvalidOperationException>(() => RuntimeConfigurationGuard.Validate(
            new TestHostEnvironment(),
            Configuration((DemoMode.EnabledKey, "true"), ("PasswordReset:ExposeResetToken", "true"))));
    }

    private static string Concrete(string template) =>
        Regex.Replace(template, "\\{[^}]+\\}", "7d7f3a4e-0f61-4c53-9a5e-1f0b2d3c4e5f").TrimEnd('/');

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(value => value.Key, value => (string?)value.Value))
            .Build();

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "StockFlow.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
