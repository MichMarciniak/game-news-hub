using System.Net;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData;
using GameNewsHub.Tests.Integration.TestData.Games;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace GameNewsHub.Tests.Integration.Api.Steam;

public class ImportOwnedGamesTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    private const ulong SteamId = 76561198000000001;
    private const ulong WitcherSteamAppId = 292030;
    private const ulong PortalSteamAppId = 620;

    [Fact]
    public async Task GetOwnedGames_WhenAllGamesAreInCatalog_SkipsIgdb()
    {
        var witcher = new GameBuilder().WithTitle("The Witcher 3").WithIgdbId(1942).Build();
        witcher.SteamAppId = WitcherSteamAppId;
        var portal = new GameBuilder().WithTitle("Portal 2").WithIgdbId(72).Build();
        portal.SteamAppId = PortalSteamAppId;
        await SaveAsync(CreateSteamUser(), witcher, portal);

        Fixture.Steam.StubOwnedGames(SteamId, (WitcherSteamAppId, 90), (PortalSteamAppId, 45));
        var result = await ImportOwnedGamesAsync();

        Assert.Equal(2, result.Requested);
        Assert.Equal(2, result.Found);
        Assert.False(result.IgdbUnavailable);
        Assert.Collection(result.Games.OrderBy(game => game.SteamAppId),
            game => AssertImportedGame(game, portal, 45),
            game => AssertImportedGame(game, witcher, 90));
        Assert.Empty(Fixture.Igdb.Server.LogEntries);
    }

    [Fact]
    public async Task GetOwnedGames_WhenIgdbKnowsOnlyOneGame_ImportsThatGame()
    {
        await SaveAsync(CreateSteamUser());
        Fixture.Steam.StubOwnedGames(SteamId, (WitcherSteamAppId, 90), (PortalSteamAppId, 45));
        var lookup = Request.Create().WithPath("/external_games").UsingPost();
        var games = Request.Create().WithPath("/games").UsingPost();
        Fixture.Igdb.Server.Given(lookup)
            .RespondWith(Response.Create().WithBodyAsJson(new[] { new { game = 1942, uid = "292030" } }));
        Fixture.Igdb.Server.Given(games)
            .RespondWith(Response.Create().WithBodyAsJson(new[]
            {
                new
                {
                    id = 1942,
                    name = "The Witcher 3",
                    external_games = new[] { new { uid = "292030", external_game_source = 1 } }
                }
            }));

        var result = await ImportOwnedGamesAsync();

        Assert.Equal(2, result.Requested);
        Assert.Equal(1, result.Found);
        Assert.False(result.IgdbUnavailable);
        var lookupRequest = Assert.Single(Fixture.Igdb.Server.FindLogEntries(lookup)).RequestMessage;
        Assert.NotNull(lookupRequest);
        Assert.Contains("\"292030\"", lookupRequest.Body);
        Assert.Contains("\"620\"", lookupRequest.Body);
        Assert.Single(Fixture.Igdb.Server.FindLogEntries(games));

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var savedGame = await context.Games.SingleAsync();
        Assert.Equal(1942, savedGame.IgdbId);
        Assert.Equal(WitcherSteamAppId, savedGame.SteamAppId);
        AssertImportedGame(Assert.Single(result.Games), savedGame, 90);
    }

    private async Task<SteamGameWrapperDto> ImportOwnedGamesAsync()
    {
        using var client = Fixture.Factory.CreateClient();
        using var response = await client.GetAsync("/steam/import/games");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SteamGameWrapperDto>();
        Assert.NotNull(result);
        return result;
    }

    private static AppUser CreateSteamUser()
    {
        var user = TestUser.Create();
        user.SteamProfile = new SteamProfile { SteamId = SteamId, AppUserId = user.Id };
        return user;
    }

    private static void AssertImportedGame(SteamGameDto imported, Game game, long playtimeMinutes)
    {
        Assert.Equal(game.Id, imported.Id);
        Assert.Equal(game.Title, imported.Title);
        Assert.Equal(game.SteamAppId, imported.SteamAppId);
        Assert.Equal(playtimeMinutes, imported.PlaytimeForeverMinutes);
    }
}
