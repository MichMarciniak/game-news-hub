using System.Globalization;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Contracts.Shared;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.WebUtilities;

namespace GameNewsHub.Tests.Integration.Api.Games;

public class GameSearchTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Theory]
    [InlineData(true, false, null, false, new[] { "Amber Atlas", "Blue Beacon", "Crimson Atlas" })]
    [InlineData(false, true, null, false, new[] { "Amber Atlas", "Blue Beacon", "Dusk Atlas" })]
    [InlineData(false, false, "ATLAS", false, new[] { "Amber Atlas", "Crimson Atlas", "Dusk Atlas" })]
    [InlineData(false, false, null, false, new[] { "Amber Atlas", "Blue Beacon", "Crimson Atlas", "Dusk Atlas", "Ember Vale" })]
    [InlineData(false, false, null, true, new[] { "Ember Vale", "Dusk Atlas", "Crimson Atlas", "Blue Beacon", "Amber Atlas" })]
    [InlineData(true, true, null, false, new[] { "Amber Atlas", "Blue Beacon" })]
    [InlineData(true, true, "atlas", false, new[] { "Amber Atlas" })]
    public async Task SearchReturnsExpectedGamesInNameOrder(
        bool filterByGenre, bool filterByPlatform, string? text, bool descending, string[] expectedTitles)
    {
        var rpg = new Genre { IgdbId = 12, Name = "RPG" };
        var strategy = new Genre { IgdbId = 15, Name = "Strategy" };
        var desktop = new Platform
        {
            IgdbId = 6, Name = "Windows", PlatformGroup = new PlatformGroup { Name = "Desktop test" }
        };
        var linux = new Platform
        {
            IgdbId = 3, Name = "Linux", PlatformGroup = desktop.PlatformGroup
        };
        var console = new Platform
        {
            IgdbId = 167, Name = "PlayStation 5", PlatformGroup = new PlatformGroup { Name = "Console test" }
        };
        await SaveAsync(
            CreateGame(101, "Dusk Atlas", strategy, desktop),
            CreateGame(102, "Blue Beacon", rpg, linux),
            CreateGame(103, "Ember Vale", strategy, console),
            CreateGame(104, "Crimson Atlas", rpg, console),
            CreateGame(105, "Amber Atlas", rpg, desktop));

        var url = QueryHelpers.AddQueryString("/games/search", new Dictionary<string, string?>
        {
            ["sortBy"] = nameof(GameSortBy.Name),
            ["descending"] = descending ? "true" : "false",
            ["genreIds"] = filterByGenre ? rpg.Id.ToString(CultureInfo.InvariantCulture) : null,
            ["platformIds"] = filterByPlatform ? desktop.PlatformGroupId.ToString(CultureInfo.InvariantCulture) : null,
            ["query"] = text
        });
        using var client = Fixture.Factory.CreateClient();
        var result = await client.GetFromJsonAsync<SearchDto<GameListItemDto>>(url);

        Assert.NotNull(result);
        Assert.Equal(expectedTitles.Length, result.Total);
        Assert.Equal(expectedTitles, result.Items.Select(game => game.Title).ToArray());
    }

    private static Game CreateGame(int igdbId, string title, Genre genre, Platform platform) => new()
    {
        IgdbId = igdbId,
        Title = title,
        Genres = [genre],
        Platforms = [platform]
    };
}
