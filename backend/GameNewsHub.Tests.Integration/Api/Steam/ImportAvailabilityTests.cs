using System.Net;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Contracts.User;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace GameNewsHub.Tests.Integration.Api.Steam;

public class ImportAvailabilityTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    private const ulong SteamId = 76561198000000001;
    private const ulong CatalogAppId = 620;
    private const ulong UnknownAppId = 292030;

    [Theory]
    [InlineData("/steam/import/games", "/IPlayerService/GetOwnedGames/v0001/")]
    [InlineData("/steam/import/wishlist", "/IWishlistService/GetWishlist/v0001/")]
    public async Task Import_WhenSteamIsUnavailable_ReturnsServiceUnavailable(string endpoint, string steamPath)
    {
        await SaveAsync(CreateSteamUser());
        Fixture.Steam.StubUnavailable(steamPath);

        using var client = Fixture.Factory.CreateClient();
        using var response = await client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Steam.Unavailable", problem.Type);
        Assert.Equal("Steam api unavailable. Try again later.", problem.Detail);
        Assert.Empty(Fixture.Igdb.Server.LogEntries);
    }

    [Fact]
    public async Task OwnedGames_WhenIgdbIsUnavailable_ReturnsCatalogGamesWithWarning()
    {
        var game = CreateCatalogGame();
        await SaveAsync(CreateSteamUser(), game);
        Fixture.Steam.StubOwnedGames(SteamId, (CatalogAppId, 90), (UnknownAppId, 45));
        StubIgdbUnavailable();

        using var client = Fixture.Factory.CreateClient();
        var result = await client.GetFromJsonAsync<SteamGameWrapperDto>("/steam/import/games");

        Assert.NotNull(result);
        Assert.True(result.IgdbUnavailable);
        Assert.Equal(2, result.Requested);
        Assert.Equal(1, result.Found);
        var imported = Assert.Single(result.Games);
        Assert.Equal(game.Id, imported.Id);
        Assert.Equal(90L, imported.PlaytimeForeverMinutes);
    }

    [Fact]
    public async Task Wishlist_WhenIgdbIsUnavailable_AddsOnlyCatalogGamesAndReturnsWarning()
    {
        var game = CreateCatalogGame();
        await SaveAsync(CreateSteamUser(), game);
        Fixture.Steam.StubWishlist(CatalogAppId, UnknownAppId);
        StubIgdbUnavailable();

        using var client = Fixture.Factory.CreateClient();
        var result = await client.GetFromJsonAsync<WishlistDto>("/steam/import/wishlist");

        Assert.NotNull(result);
        Assert.True(result.IgdbUnavailable);
        Assert.Equal(2, result.AllCount);
        Assert.Equal(1, result.ImportedCount);

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.Include(user => user.WishlistedGames).SingleAsync();
        Assert.Equal(game.Id, Assert.Single(user.WishlistedGames).Id);
    }

    private void StubIgdbUnavailable()
    {
        Fixture.Igdb.Server.Given(Request.Create().WithPath("/external_games").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(503));
    }

    private static AppUser CreateSteamUser()
    {
        var user = TestUser.Create();
        user.SteamProfile = new SteamProfile { SteamId = SteamId, AppUserId = user.Id };
        return user;
    }

    private static Game CreateCatalogGame() => new()
    {
        Title = "Portal 2",
        IgdbId = 72,
        SteamAppId = CatalogAppId
    };
}
