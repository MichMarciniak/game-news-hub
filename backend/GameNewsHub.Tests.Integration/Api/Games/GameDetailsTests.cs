using System.Net;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;

namespace GameNewsHub.Tests.Integration.Api.Games;

public class GameDetailsTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task GetDetails_ReturnsGenreGroupedPlatformsAndAddOns()
    {
        var genre = new Genre { IgdbId = 12, Name = "RPG" };
        var desktop = new PlatformGroup { Name = "Desktop test" };
        var windows = new Platform { IgdbId = 6, Name = "Windows", PlatformGroup = desktop };
        var linux = new Platform { IgdbId = 3, Name = "Linux", PlatformGroup = desktop };
        var game = new Game
        {
            IgdbId = 101,
            Title = "Amber Atlas",
            Summary = "An exploration RPG",
            CoverUrl = "https://example.test/amber-atlas.jpg",
            Genres = [genre],
            Platforms = [windows, linux]
        };
        var addon = new Game { IgdbId = 102, Title = "Amber Atlas Expansion", Type = GameType.DlcAddon, ParentGame = game };
        await SaveAsync(addon);

        using var client = Fixture.Factory.CreateClient();
        var result = await client.GetFromJsonAsync<GameDetailDto>($"/games/{game.Id}");

        Assert.NotNull(result);
        Assert.Equal(game.Id, result.Id);
        Assert.Equal(game.Title, result.Title);
        Assert.Equal(game.Summary, result.Summary);
        Assert.Equal(game.CoverUrl, result.CoverUrl);
        Assert.Equal(GameTypeString.MainGame, result.Type);
        Assert.Equal(genre.Name, Assert.Single(result.Genres).Name);
        var platformGroup = Assert.Single(result.PlatformGroups);
        Assert.Equal(desktop.Id, platformGroup.Id);
        Assert.Equal(desktop.Name, platformGroup.Name);
        Assert.Equal([linux.Id, windows.Id], platformGroup.Platforms.OrderBy(platform => platform.Name)
            .Select(platform => platform.Id).ToArray());
        Assert.Equal(addon.Id, Assert.Single(result.Addons).Id);
    }

    [Fact]
    public async Task GetDetails_WhenGameDoesNotExist_ReturnsNotFound()
    {
        using var client = Fixture.Factory.CreateClient();
        using var response = await client.GetAsync("/games/12345");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
