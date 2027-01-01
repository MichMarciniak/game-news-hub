using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Sync.Core.Events;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameNewsHub.Tests.Integration.Sync.Discovery;

public class EventDiscoveryTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    private static readonly DateTimeOffset Start = new(2026, 6, 8, 18, 0, 0, TimeSpan.Zero);
    private const string SeriesName = "International Independent Games Showcase";

    [Fact]
    public async Task Discovery_GroupsNewEditionsAndDoesNotDuplicateEventsOnRerun()
    {
        var request = Fixture.Igdb.StubPost("/events", DateRangeQuery(), new[]
        {
            RemoteEvent(101, $"{SeriesName} 2026"),
            RemoteEvent(102, $"{SeriesName}e 2025"),
            RemoteEvent(101, "Duplicate from IGDB"),
            RemoteEvent(103, "Puzzle Direct")
        });

        await DiscoverAsync();
        await DiscoverAsync();

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Events.AsNoTracking().ToDictionaryAsync(evt => evt.IgdbId);
        Assert.Equal(3, saved.Count);
        Assert.Equal(2, await db.EventSeries.CountAsync());
        Assert.All(saved.Values, evt => Assert.Equal(EventSyncStatus.Pending, evt.Status));
        Assert.Equal($"{SeriesName} 2026", saved[101].Name);
        Assert.Equal(SeriesName, saved[101].NormalizedName);
        Assert.Equal(Start, saved[101].StartTime);
        Assert.Equal(Start.AddHours(1), saved[101].EndTime);
        Assert.Equal("IGDB description", saved[101].Description);
        Assert.Equal("https://example.test/live", saved[101].LiveStreamUrl);
        Assert.Equal(saved[101].EventSeriesId, saved[102].EventSeriesId);
        Assert.NotEqual(saved[101].EventSeriesId, saved[103].EventSeriesId);
        Assert.Equal(2, Fixture.Igdb.Server.FindLogEntries(request).Count());
    }

    [Fact]
    public async Task Discovery_ReusesExistingSeriesForMatchingAndSimilarNames()
    {
        var existing = CreateReadyEvent(101, SeriesName);
        await SaveAsync(existing);
        Fixture.Igdb.StubPost("/events", DateRangeQuery(), new[]
        {
            RemoteEvent(102, $"{SeriesName} 2026"),
            RemoteEvent(103, $"{SeriesName}e 2025")
        });

        await DiscoverAsync();

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var added = await db.Events.AsNoTracking().Where(evt => evt.IgdbId != 101).ToListAsync();
        Assert.Equal(2, added.Count);
        Assert.All(added, evt => Assert.Equal(existing.EventSeriesId, evt.EventSeriesId));
        Assert.Equal(1, await db.EventSeries.CountAsync());
    }

    [Theory]
    [InlineData(true, false, EventSyncStatus.ToUpdate)]
    [InlineData(false, true, EventSyncStatus.ToUpdate)]
    [InlineData(false, false, EventSyncStatus.Ready)]
    public async Task Discovery_MarksOnlyChangedEventsWithoutReplacingTheirData(
        bool changeDescription, bool changeGames, EventSyncStatus expectedStatus)
    {
        var existing = CreateReadyEvent(101, SeriesName);
        existing.Games.Add(new Game { IgdbId = 501, Title = "First game" });
        existing.Games.Add(new Game { IgdbId = 502, Title = "Second game" });
        await SaveAsync(existing);
        Fixture.Igdb.StubPost("/events", DateRangeQuery(), new[]
        {
            RemoteEvent(101, SeriesName, changeDescription ? "Updated description" : existing.Description,
                changeGames ? [502, 503] : [502, 501])
        });

        await DiscoverAsync();

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Events.AsNoTracking().Include(evt => evt.Games).SingleAsync();
        Assert.Equal(existing.Id, saved.Id);
        Assert.Equal(existing.EventSeriesId, saved.EventSeriesId);
        Assert.Equal(expectedStatus, saved.Status);
        Assert.Equal(existing.Description, saved.Description);
        Assert.Equal([501, 502], saved.Games.Select(game => game.IgdbId).Order().ToArray());
    }

    private async Task DiscoverAsync()
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<EventDiscoveryService>();
        await service.DiscoverNewEventsAsync(Start.AddDays(-1).ToUnixTimeSeconds(),
            Start.AddDays(1).ToUnixTimeSeconds());
    }

    private static string DateRangeQuery() =>
        $"where start_time >= {Start.AddDays(-1).ToUnixTimeSeconds()} & start_time <= {Start.AddDays(1).ToUnixTimeSeconds()} & id > 0;";

    private static Event CreateReadyEvent(int igdbId, string name)
    {
        var evt = new EventBuilder().WithIgdbId(igdbId).WithName(name).WithDescription("IGDB description")
            .WithStartTime(Start).WithEndTime(Start.AddHours(1)).WithStatus(EventSyncStatus.Ready).Build();
        evt.LiveStreamUrl = "https://example.test/live";
        return evt;
    }

    private static object RemoteEvent(int igdbId, string name, string description = "IGDB description",
        int[]? gameIds = null) => new
    {
        id = igdbId,
        name,
        description,
        start_time = Start.ToUnixTimeSeconds(),
        end_time = Start.AddHours(1).ToUnixTimeSeconds(),
        live_stream_url = "https://example.test/live",
        games = (gameIds ?? []).Select(id => new { id }).ToArray()
    };
}
