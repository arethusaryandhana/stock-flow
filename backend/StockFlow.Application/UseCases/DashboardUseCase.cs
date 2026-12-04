using StockFlow.Application.Abstractions.Repositories;
using StockFlow.Application.Abstractions.UseCases;
using StockFlow.Application.Models;

namespace StockFlow.Application.UseCases;

public sealed class DashboardUseCase(IDashboardRepository dashboard, TimeProvider? clock = null) : IDashboardUseCase
{
    public const int ActivityDays = 30;

    private readonly TimeProvider clock = clock ?? TimeProvider.System;

    public Task<DashboardResponse> GetAsync(CancellationToken cancellationToken = default) =>
        dashboard.GetAsync(cancellationToken);

    /// <summary>
    /// The last <see cref="ActivityDays"/> calendar days, today included, in the viewer's time zone, so
    /// a sale at 06:00 in Jakarta counts on that local day rather than on the UTC day before.
    /// An unknown or non-IANA zone falls back to UTC.
    /// </summary>
    public async Task<DashboardActivityResponse> GetActivityAsync(
        string? timeZone,
        CancellationToken cancellationToken = default)
    {
        var zone = ResolveTimeZone(timeZone);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, zone));
        var from = localToday.AddDays(-(ActivityDays - 1));
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(from.ToDateTime(TimeOnly.MinValue), zone);

        var totals = (await dashboard.GetDailyMovementTotalsAsync(fromUtc, zone.Id, cancellationToken))
            .ToDictionary(day => day.Date);
        var days = Enumerable.Range(0, ActivityDays)
            .Select(offset => from.AddDays(offset))
            .Select(date => totals.TryGetValue(date, out var day) ? day : new DashboardActivityDayResponse(date, 0, 0))
            .ToArray();

        return new DashboardActivityResponse(zone.Id, from, localToday, days);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZone)
    {
        // PostgreSQL only knows IANA names, so a Windows zone name must never reach the query.
        if (!string.IsNullOrWhiteSpace(timeZone) &&
            TimeZoneInfo.TryFindSystemTimeZoneById(timeZone.Trim(), out var zone) &&
            zone.HasIanaId)
            return zone;

        return TimeZoneInfo.Utc;
    }
}
