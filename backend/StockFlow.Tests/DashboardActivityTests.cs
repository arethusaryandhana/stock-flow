using StockFlow.Application.Abstractions.Repositories;
using StockFlow.Application.Models;
using StockFlow.Application.UseCases;

namespace StockFlow.Tests;

public sealed class DashboardActivityTests
{
    [Fact]
    public async Task Activity_covers_the_last_30_local_days_and_fills_quiet_days()
    {
        // 20:00 UTC on 3 Dec is already 03:00 on 4 Dec in Jakarta (UTC+7).
        var repository = new StubDashboardRepository(
            new DashboardActivityDayResponse(new DateOnly(2026, 12, 4), 12, 5),
            new DashboardActivityDayResponse(new DateOnly(2026, 11, 20), 40, 0));
        var useCase = new DashboardUseCase(repository, new FixedClock(new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc)));

        var activity = await useCase.GetActivityAsync("Asia/Jakarta");

        Assert.Equal("Asia/Jakarta", activity.TimeZone);
        Assert.Equal(new DateOnly(2026, 12, 4), activity.To);
        Assert.Equal(new DateOnly(2026, 11, 5), activity.From);
        Assert.Equal(new DateTime(2026, 11, 4, 17, 0, 0, DateTimeKind.Utc), repository.RequestedFromUtc);
        Assert.Equal("Asia/Jakarta", repository.RequestedTimeZone);
        Assert.Equal(DashboardUseCase.ActivityDays, activity.Days.Count);
        Assert.Equal(activity.From, activity.Days[0].Date);
        Assert.Equal(activity.To, activity.Days[^1].Date);
        Assert.Equal((12m, 5m), (activity.Days[^1].Inbound, activity.Days[^1].Outbound));
        Assert.Equal(40m, activity.Days.Single(day => day.Date == new DateOnly(2026, 11, 20)).Inbound);
        Assert.Equal(0m, activity.Days.Single(day => day.Date == new DateOnly(2026, 11, 21)).Inbound);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mars/Olympus")]
    [InlineData("Asia/Jakarta'; DROP TABLE users; --")]
    public async Task Activity_falls_back_to_utc_for_unknown_time_zones(string? timeZone)
    {
        var repository = new StubDashboardRepository();
        var useCase = new DashboardUseCase(repository, new FixedClock(new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc)));

        var activity = await useCase.GetActivityAsync(timeZone);

        Assert.Equal(TimeZoneInfo.Utc.Id, repository.RequestedTimeZone);
        Assert.Equal(new DateOnly(2026, 12, 3), activity.To);
        Assert.Equal(new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc), repository.RequestedFromUtc);
        Assert.All(activity.Days, day => Assert.Equal((0m, 0m), (day.Inbound, day.Outbound)));
    }

    private sealed class FixedClock(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    private sealed class StubDashboardRepository(params DashboardActivityDayResponse[] days) : IDashboardRepository
    {
        public DateTime RequestedFromUtc { get; private set; }
        public string? RequestedTimeZone { get; private set; }

        public Task<DashboardResponse> GetAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DashboardActivityDayResponse>> GetDailyMovementTotalsAsync(
            DateTime fromUtc,
            string ianaTimeZone,
            CancellationToken cancellationToken = default)
        {
            RequestedFromUtc = fromUtc;
            RequestedTimeZone = ianaTimeZone;
            return Task.FromResult<IReadOnlyList<DashboardActivityDayResponse>>(days);
        }
    }
}
