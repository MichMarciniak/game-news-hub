using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Sync.Core.Events;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;

namespace GameNewsHub.Tests.Integration.Sync.Hydration;

public class EventHydrationTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    private readonly DateTimeOffset _start = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    [Fact]
    public async Task Hydration_SavesDetailsGamesAndGenreWeightsForPendingEvent()
    {
        var evt = CreateEvent(101, EventSyncStatus.Pending);
        var existingGenre = new Genre { IgdbId = 12, Name = "RPG" };
        var existingGame = new Game { IgdbId = 501, Title = "Catalog game", Genres = [existingGenre] };
        await SaveAsync(evt, existingGame);

        var eventRequest = Fixture.Igdb.StubPost("/events", "where id = (101);",
            new[] { RemoteEvent(101, [501, 502]) });
        var gameRequest = Fixture.Igdb.StubPost("/games", "where id = (502);", new[]
        {
            new
            {
                id = 502,
                name = "New game",
                genres = new[] { new { id = 12, name = "RPG" }, new { id = 15, name = "Strategy" } },
                platforms = new[] { new { id = 6, name = "Windows" } }
            }
        });

        await HydrateAsync();

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Events.AsNoTracking().Include(item => item.Games).Include(item => item.GenreWeights)
            .SingleAsync();
        Assert.Equal(evt.Id, saved.Id);
        Assert.Equal(evt.EventSeriesId, saved.EventSeriesId);
        AssertUpdatedDetails(saved);
        Assert.Equal(EventSyncStatus.Ready, saved.Status);
        Assert.Equal([501, 502], saved.Games.Select(game => game.IgdbId).Order().ToArray());
        Assert.Equal(existingGame.Id, saved.Games.Single(game => game.IgdbId == 501).Id);
        var imported = await db.Games.AsNoTracking().Include(game => game.Genres)
            .Include(game => game.Platforms).ThenInclude(platform => platform.PlatformGroup)
            .SingleAsync(game => game.IgdbId == 502);
        Assert.Equal("New game", imported.Title);
        Assert.Equal("PC", Assert.Single(imported.Platforms).PlatformGroup.Name);
        var newGenre = imported.Genres.Single(genre => genre.IgdbId == 15);
        Assert.Equal("Strategy", newGenre.Name);
        Assert.Equal(2, await db.Genres.CountAsync());
        Assert.Equal(2, saved.GenreWeights.Count);
        Assert.Equal(2d / 3, saved.GenreWeights.Single(weight => weight.GenreId == existingGenre.Id).Weight, 8);
        Assert.Equal(1d / 3, saved.GenreWeights.Single(weight => weight.GenreId == newGenre.Id).Weight, 8);
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(eventRequest));
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(gameRequest));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hydration_ReplacesOldGamesAndWeightsOnEventsMarkedForUpdate(bool hasGames)
    {
        var retainedGenre = new Genre { IgdbId = 12, Name = "RPG" };
        var obsoleteGenre = new Genre { IgdbId = 15, Name = "Strategy" };
        var oldGame = new Game { IgdbId = 501, Title = "Previously announced", Genres = [retainedGenre, obsoleteGenre] };
        var nextGame = new Game { IgdbId = 502, Title = "Newly announced", Genres = [retainedGenre] };
        await SaveAsync(oldGame, nextGame);
        var evt = CreateEvent(101, EventSyncStatus.ToUpdate);
        evt.Games.Add(oldGame);
        evt.GenreWeights.Add(new EventGenreWeight { GenreId = retainedGenre.Id, Weight = .5 });
        evt.GenreWeights.Add(new EventGenreWeight { GenreId = obsoleteGenre.Id, Weight = .5 });
        // The game was saved in a different context, so attach it before seeding the relationship.
        await using (var scope = Fixture.SyncServices.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Attach(oldGame);
            db.Events.Add(evt);
            await db.SaveChangesAsync();
        }

        Fixture.Igdb.StubPost("/events", "where id = (101);",
            new[] { RemoteEvent(101, hasGames ? [502] : []) });

        await HydrateAsync();

        await using var verification = Fixture.SyncServices.CreateAsyncScope();
        var context = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await context.Events.AsNoTracking().Include(item => item.Games)
            .Include(item => item.GenreWeights).SingleAsync();
        Assert.Equal(evt.Id, saved.Id);
        Assert.Equal(evt.EventSeriesId, saved.EventSeriesId);
        AssertUpdatedDetails(saved);
        if (hasGames)
        {
            Assert.Equal(EventSyncStatus.Ready, saved.Status);
            Assert.Equal(nextGame.Id, Assert.Single(saved.Games).Id);
            var weight = Assert.Single(saved.GenreWeights);
            Assert.Equal(retainedGenre.Id, weight.GenreId);
            Assert.Equal(1, weight.Weight);
        }
        else
        {
            Assert.Equal(EventSyncStatus.NoData, saved.Status);
            Assert.Empty(saved.Games);
            Assert.Empty(saved.GenreWeights);
        }

        Assert.Equal(2, await context.Games.CountAsync());
        Assert.Empty(Fixture.Igdb.Server.FindLogEntries(Request.Create().WithPath("/games").UsingPost()));
    }

    [Fact]
    public async Task Hydration_SkipsReadyAndOlderEventsInTheNormalRun()
    {
        var pending = CreateEvent(101, EventSyncStatus.Pending);
        var ready = CreateEvent(102, EventSyncStatus.Ready);
        var old = CreateEvent(103, EventSyncStatus.ToUpdate);
        old.StartTime = _start.AddDays(-31);
        await SaveAsync(pending, ready, old);
        var events = Fixture.Igdb.StubPost("/events", "where id = (101);", new[] { RemoteEvent(101, []) });

        await HydrateAsync();

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Events.AsNoTracking().ToDictionaryAsync(evt => evt.IgdbId);
        Assert.Equal(EventSyncStatus.NoData, saved[101].Status);
        Assert.Equal("Updated showcase", saved[101].Name);
        Assert.Equal(EventSyncStatus.Ready, saved[102].Status);
        Assert.Equal(ready.Name, saved[102].Name);
        Assert.Equal(EventSyncStatus.ToUpdate, saved[103].Status);
        Assert.Equal(old.Name, saved[103].Name);
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(events));
    }

    private Event CreateEvent(int igdbId, EventSyncStatus status) => new EventBuilder()
        .WithIgdbId(igdbId).WithName("Old showcase").WithDescription("Old description")
        .WithStartTime(_start).WithEndTime(_start.AddHours(1)).WithStatus(status).Build();

    private object RemoteEvent(int igdbId, int[] gameIds) => new
    {
        id = igdbId,
        name = "Updated showcase",
        description = "New description",
        start_time = _start.AddHours(1).ToUnixTimeSeconds(),
        end_time = (long?)null,
        live_stream_url = "https://example.test/stream",
        games = gameIds.Select(id => new { id }).ToArray()
    };

    private void AssertUpdatedDetails(Event evt)
    {
        Assert.Equal("Updated showcase", evt.Name);
        Assert.Equal("New description", evt.Description);
        Assert.Equal(_start.AddHours(1), evt.StartTime);
        Assert.Null(evt.EndTime);
        Assert.Equal("https://example.test/stream", evt.LiveStreamUrl);
    }

    private async Task HydrateAsync()
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EventHydrationService>().HydratePendingEventsAsync();
    }
}
