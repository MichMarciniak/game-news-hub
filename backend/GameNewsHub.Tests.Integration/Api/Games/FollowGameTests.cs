using System.Net;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData;

namespace GameNewsHub.Tests.Integration.Api.Games;

public class FollowGameTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task FollowAndUnfollow_ChangesUsersFollowedGames()
    {
        var game = new Game { IgdbId = 101, Title = "Amber Atlas" };
        await SaveAsync(TestUser.Create(), game);
        using var client = Fixture.Factory.CreateClient();
        var followUrl = $"/games/{game.Id}/follow";

        using var follow = await client.PostAsync(followUrl, null);
        Assert.Equal(HttpStatusCode.NoContent, follow.StatusCode);
        var following = await client.GetFromJsonAsync<List<GameListItemDto>>("/users/me/followed-games");
        Assert.NotNull(following);
        Assert.Equal(game.Id, Assert.Single(following).Id);

        using var unfollow = await client.DeleteAsync(followUrl);
        Assert.Equal(HttpStatusCode.NoContent, unfollow.StatusCode);
        var afterUnfollow = await client.GetFromJsonAsync<List<GameListItemDto>>("/users/me/followed-games");
        Assert.NotNull(afterUnfollow);
        Assert.Empty(afterUnfollow);
    }
}
