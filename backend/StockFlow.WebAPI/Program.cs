using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using StockFlow.Application.Abstractions.Services;
using StockFlow.Infrastructure;
using StockFlow.WebAPI;
using StockFlow.WebAPI.Endpoints;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

var runMigrationCommand = args.Length > 0 &&
    string.Equals(args[0], DatabaseMigrator.Command, StringComparison.OrdinalIgnoreCase);
var builder = WebApplication.CreateBuilder(runMigrationCommand ? args[1..] : args);

RuntimeConfigurationGuard.Validate(builder.Environment, builder.Configuration);
// Fail at startup, not on the first login, when the cookie SameSite setting is invalid.
SessionCookie.GetSameSite(builder.Configuration);

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key wajib diisi dengan secret minimal 32 byte.");

if (!builder.Environment.IsDevelopment() &&
    jwtKey.Contains("development", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Development JWT key tidak boleh digunakan di production.");
}

builder.Host.UseSerilog();
builder.Services.AddHttpContextAccessor();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUserService, HttpCurrentUserService>();
builder.Services.AddStockFlowEndpoints();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddDbContextCheck<StockFlowDbContext>();
var forwardedHeadersEnabled = ForwardedHeadersSetup.IsEnabled(builder.Configuration);
if (forwardedHeadersEnabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(
        options => ForwardedHeadersSetup.Configure(options, builder.Configuration));
}
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = RateLimitingSetup.CreateGlobalLimiter(builder.Configuration);
    options.AddPolicy(RateLimitingSetup.AuthPolicy, RateLimitingSetup.AuthPartition);
    options.OnRejected = (context, _) => new ValueTask(SecurityErrorResponseWriter.WriteAsync(
        context.HttpContext,
        StatusCodes.Status429TooManyRequests,
        "Terlalu banyak permintaan. Silakan coba lagi sebentar lagi."));
});
builder.Services.AddCors(options =>
    options.AddPolicy(
        "web",
        policy => policy
            .WithOrigins(builder.Configuration["WebOrigin"] ?? "http://localhost:5173")
            .AllowCredentials()
            .AllowAnyHeader()
            .AllowAnyMethod()));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization"))
                    context.Token = context.Request.Cookies[SessionCookie.Name];
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var rawUserId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                var rawTokenVersion = context.Principal?.FindFirstValue("token_version");
                var rawTokenId = context.Principal?.FindFirstValue("session_id");
                var rawTokenExpiry = context.Principal?.FindFirstValue("session_expires_at");

                if (!Guid.TryParse(rawUserId, out var userId) ||
                    !int.TryParse(rawTokenVersion, out var tokenVersion) ||
                    string.IsNullOrWhiteSpace(rawTokenId) ||
                    !long.TryParse(rawTokenExpiry, out _))
                {
                    context.Fail("Token tidak memiliki identitas sesi yang valid.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<StockFlowDbContext>();
                var tokenRevocations = context.HttpContext.RequestServices
                    .GetRequiredService<ISessionTokenRevocationService>();
                if (await tokenRevocations.IsRevokedAsync(rawTokenId, context.HttpContext.RequestAborted))
                {
                    context.Fail("Sesi sudah tidak berlaku.");
                    return;
                }

                var sessionIsValid = await db.UsersSet.AsNoTracking().AnyAsync(
                    user => user.Id == userId && user.IsActive && user.Role.IsActive && user.TokenVersion == tokenVersion,
                    context.HttpContext.RequestAborted);

                if (!sessionIsValid)
                    context.Fail("Sesi sudah tidak berlaku.");
            },
            OnChallenge = async context =>
            {
                // The JWT handler returns an empty 401 response by default.
                // Always return the API's JSON error contract instead.
                context.HandleResponse();
                if (!context.Request.Headers.ContainsKey("Authorization"))
                    SessionCookie.Clear(context.HttpContext);
                await SecurityErrorResponseWriter.WriteAsync(
                    context.HttpContext,
                    StatusCodes.Status401Unauthorized,
                    "Autentikasi diperlukan. Silakan login kembali.");
            },
            OnForbidden = context => SecurityErrorResponseWriter.WriteAsync(
                context.HttpContext,
                StatusCodes.Status403Forbidden,
                "Anda tidak memiliki izin untuk mengakses resource ini.")
        };
    });
builder.Services.AddAuthorization(options =>
{
    PermissionPolicies.Register(options);
    // Fail closed: every endpoint requires an authenticated user unless it is
    // deliberately marked with AllowAnonymous. This protects future endpoints
    // even when a developer forgets to add RequireAuthorization explicitly.
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

var app = builder.Build();

// Must run first so rate limiting, logging, and request scheme see the real client.
if (forwardedHeadersEnabled)
    app.UseForwardedHeaders();

app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Swagger must run before authorization: the fallback policy otherwise
    // challenges its non-endpoint assets before Swagger can serve them.
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("web");
var configuredWebOrigin = builder.Configuration["WebOrigin"] ?? "http://localhost:5173";
app.Use(async (context, next) =>
{
    if (!MutationOriginPolicy.IsAllowed(context.Request, configuredWebOrigin))
    {
        await SecurityErrorResponseWriter.WriteAsync(
            context,
            StatusCodes.Status403Forbidden,
            "Permintaan perubahan data harus berasal dari aplikasi StockFlow.");
        return;
    }

    await next();
});
if (DemoMode.IsEnabled(builder.Configuration))
{
    app.Use(async (context, next) =>
    {
        if (DemoMode.IsBlocked(context.Request.Method, context.Request.Path))
        {
            await SecurityErrorResponseWriter.WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                DemoMode.BlockedMessage);
            return;
        }

        await next();
    });
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStockFlowEndpoints();
app.MapHealthChecks("/health").RequireAuthorization();

if (runMigrationCommand)
{
    // Controlled release step: `dotnet StockFlow.WebAPI.dll migrate` applies migrations,
    // reference roles, and the optional first Admin account, then exits without serving HTTP.
    await DatabaseMigrator.RunAsync(app.Services, builder.Configuration, app.Logger);
    return;
}

if (builder.Configuration.GetValue<bool>("Database:ApplyMigrations"))
    await DatabaseMigrator.RunAsync(app.Services, builder.Configuration, app.Logger);

app.Run();

public sealed class CorrelationMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
            ?? Guid.NewGuid().ToString("N");

        context.Response.Headers["X-Correlation-ID"] = correlationId;

        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request error");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Terjadi kesalahan. Silakan coba kembali.",
                correlationId = context.Response.Headers["X-Correlation-ID"].ToString()
            });
        }
    }
}

public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid? UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            var rawUserId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            return Guid.TryParse(rawUserId, out var userId) ? userId : null;
        }
    }
}

public static class SecurityErrorResponseWriter
{
    public static Task WriteAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
            return Task.CompletedTask;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        return context.Response.WriteAsJsonAsync(new
        {
            message,
            statusCode,
            correlationId = context.Response.Headers["X-Correlation-ID"].FirstOrDefault()
                ?? context.TraceIdentifier
        });
    }
}
