using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Sync.Core.Games;
using GameNewsHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;

namespace GameNewsHub.Tests.Integration.Sync.Games;

public class GameSyncTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task GameSync_ImportsRequestedChildAndResolvesItsParentChain()
    {
        var child = Fixture.Igdb.StubPost("/games", "where id = (503);",
            new[] { RemoteGame(503, "Extra content", GameType.DlcAddon, parent: 502) });
        var parent = Fixture.Igdb.StubPost("/games", "where id = (502);",
            new[] { RemoteGame(502, "Expansion", GameType.Expansion, parent: 501) });
        var baseGame = Fixture.Igdb.StubPost("/games", "where id = (501);",
            new[] { RemoteGame(501, "Base game", GameType.MainGame) });

        var result = Assert.Single(await GetGamesAsync(503));

        Assert.Equal(503, result.IgdbId);
        Assert.Equal(GameType.DlcAddon, result.Type);
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Games.AsNoTracking().ToDictionaryAsync(game => game.IgdbId);
        Assert.Equal(3, saved.Count);
        Assert.Equal(saved[502].Id, saved[503].ParentGameId);
        Assert.Equal(saved[501].Id, saved[502].ParentGameId);
        Assert.Null(saved[501].ParentGameId);
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(child));
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(parent));
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(baseGame));
    }

    [Fact]
    public async Task GameSync_LinksRequestedParentAndChildrenFromOneBatch()
    {
        var request = Fixture.Igdb.StubPost("/games", "where id = (601,602,603,604);", new[]
        {
            RemoteGame(602, "Expansion", GameType.Expansion, parent: 601),
            RemoteGame(604, "Expansion DLC", GameType.DlcAddon, parent: 602),
            RemoteGame(601, "Base game", GameType.MainGame),
            RemoteGame(603, "Base game DLC", GameType.DlcAddon, parent: 601)
        });

        var result = await GetGamesAsync(601, 602, 603, 604);

        Assert.Equal([601, 602, 603, 604], result.Select(game => game.IgdbId).Order().ToArray());
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var root = await db.Games.AsNoTracking().Include(game => game.ChildGames)
            .ThenInclude(child => child.ChildGames).SingleAsync(game => game.IgdbId == 601);
        Assert.Equal([602, 603], root.ChildGames.Select(game => game.IgdbId).Order().ToArray());
        var expansion = root.ChildGames.Single(game => game.IgdbId == 602);
        Assert.Equal(604, Assert.Single(expansion.ChildGames).IgdbId);
        Assert.Equal(4, await db.Games.CountAsync());
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(request));
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(Request.Create().WithPath("/games").UsingPost()));
    }

    [Fact]
    public async Task GameSync_ReusesExistingParentWhenImportingMissingChild()
    {
        var existingParent = new Game { IgdbId = 701, Title = "Catalog game" };
        await SaveAsync(existingParent);
        var request = Fixture.Igdb.StubPost("/games", "where id = (702);",
            new[] { RemoteGame(702, "New expansion", GameType.Expansion, parent: 701) });

        var result = await GetGamesAsync(701, 702);

        Assert.Equal(2, result.Count);
        Assert.Equal(existingParent.Id, result.Single(game => game.IgdbId == 701).Id);
        Assert.Equal(existingParent.Id, result.Single(game => game.IgdbId == 702).ParentGameId);
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(request));
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(Request.Create().WithPath("/games").UsingPost()));
    }

    private async Task<List<Game>> GetGamesAsync(params int[] ids)
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IGameSyncService>().GetOrCreateGamesAsync(ids.ToList());
    }

    private static object RemoteGame(int id, string name, GameType type, int? parent = null) => new
    {
        id,
        name,
        game_type = new { id = (int)type },
        parent_game = parent
    };
}
