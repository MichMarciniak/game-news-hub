using System.Globalization;
using System.Net.Http.Json;
using GameNewsHub.Contracts.Recommendations;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData;
using GameNewsHub.Tests.Integration.TestData.Events;
using Microsoft.AspNetCore.WebUtilities;

namespace GameNewsHub.Tests.Integration.Api.Recommendations;

public class RecommendationTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    private readonly DateTimeOffset _eventTime = DateTimeOffset.UtcNow.AddDays(1);

    [Fact]
    public async Task RecommendsEventFeaturingFollowedGame()
    {
        var game = new Game { IgdbId = 101, Title = "Followed game" };
        var user = TestUser.Create();
        user.FollowedGames.Add(game);
        var candidate = CreateEvent("Game showcase", [game]);
        await SaveAsync(user, candidate);

        var recommendation = Assert.Single(await GetRecommendationsAsync());

        Assert.Equal(candidate.Id, recommendation.Id);
        Assert.Equal(new RecoLabel { Text = "Followed game", Count = 1 }, Assert.Single(recommendation.Score.Labels));
        Assert.True(recommendation.Score.Details.GameFacetContribution > 0);
    }

    [Fact]
    public async Task RecommendsEventFeaturingAddOnToFollowedGame()
    {
        var game = new Game { IgdbId = 101, Title = "Followed game" };
        var addon = new Game { IgdbId = 102, Title = "Expansion", Type = GameType.DlcAddon, ParentGame = game };
        var user = TestUser.Create();
        user.FollowedGames.Add(game);
        var candidate = CreateEvent("DLC showcase", [addon]);
        await SaveAsync(user, candidate);

        var recommendation = Assert.Single(await GetRecommendationsAsync());

        Assert.Equal(candidate.Id, recommendation.Id);
        Assert.Equal(new RecoLabel { Text = "Add-on to a followed game", Count = 1 },
            Assert.Single(recommendation.Score.Labels));
        Assert.True(recommendation.Score.Details.GameFacetContribution > 0);
    }

    [Fact]
    public async Task RecommendsAnotherEventInFollowedEventsSeries()
    {
        var series = new EventSeries();
        var followed = CreateEvent("Earlier edition", [], series);
        followed.StartTime = _eventTime.AddDays(-7);
        var candidate = CreateEvent("Next edition", [], series);
        var user = TestUser.Create();
        user.FollowedEvents.Add(followed);
        await SaveAsync(user, candidate);

        var recommendation = Assert.Single(await GetRecommendationsAsync());

        Assert.Equal(candidate.Id, recommendation.Id);
        Assert.Equal(new RecoLabel { Text = "Followed series", Count = 1 }, Assert.Single(recommendation.Score.Labels));
        Assert.True(recommendation.Score.Details.SeriesFacetContribution > 0);
    }

    [Fact]
    public async Task ReturnsBothFollowedGameAndFollowedSeriesLabels()
    {
        var game = new Game { IgdbId = 101, Title = "Followed game" };
        var series = new EventSeries();
        var user = TestUser.Create();
        user.FollowedGames.Add(game);
        user.FollowedEvents.Add(CreateEvent("Followed edition", [], series));
        var candidate = CreateEvent("Game showcase in the same series", [game], series);
        await SaveAsync(user, candidate);

        var recommendation = Assert.Single(await GetRecommendationsAsync());

        Assert.Equal(candidate.Id, recommendation.Id);
        Assert.Equal(
            [new RecoLabel { Text = "Followed game", Count = 1 }, new RecoLabel { Text = "Followed series", Count = 1 }],
            recommendation.Score.Labels.OrderBy(label => label.Text).ToArray());
        Assert.True(recommendation.Score.Details.GameFacetContribution > 0);
        Assert.True(recommendation.Score.Details.SeriesFacetContribution > 0);
    }

    [Fact]
    public async Task RanksGenreMatchesByScoreWithoutLabels()
    {
        var rpg = new Genre { IgdbId = 12, Name = "RPG" };
        var strategy = new Genre { IgdbId = 15, Name = "Strategy" };
        var user = TestUser.Create();
        user.FollowedGenres.Add(rpg);
        var mixedGame = new Game { IgdbId = 101, Title = "Strategy RPG", Genres = [rpg, strategy] };
        var rpgGame = new Game { IgdbId = 102, Title = "Pure RPG", Genres = [rpg] };
        var partialMatch = CreateEvent("Mixed showcase", [mixedGame]);
        var fullMatch = CreateEvent("RPG showcase", [rpgGame]);
        await SaveAsync(user, partialMatch, fullMatch);

        var recommendations = await GetRecommendationsAsync();

        Assert.Equal([fullMatch.Id, partialMatch.Id], recommendations.Select(item => item.Id).ToArray());
        Assert.All(recommendations, item =>
        {
            Assert.Empty(item.Score.Labels);
            Assert.True(item.Score.Details.GenreFacetContribution > 0);
        });
        Assert.True(recommendations[0].Score.Details.PersonalScore > recommendations[1].Score.Details.PersonalScore);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExcludesZeroScoreEvenWhenFillingMinimumResults(bool includePositiveMatch)
    {
        var user = TestUser.Create();
        var unmatched = CreateEvent("Unrelated showcase", []);
        var series = new EventSeries();
        var matched = CreateEvent("Next edition", [], series);
        if (includePositiveMatch)
            user.FollowedEvents.Add(CreateEvent("Followed edition", [], series));

        await SaveAsync(user, unmatched, matched);

        var recommendations = await GetRecommendationsAsync();

        if (includePositiveMatch)
        {
            var recommendation = Assert.Single(recommendations);
            Assert.Equal(matched.Id, recommendation.Id);
            Assert.True(recommendation.Score.Details.PersonalScore > 0);
        }
        else
        {
            Assert.Empty(recommendations);
        }
    }

    private Event CreateEvent(string name, List<Game> games, EventSeries? series = null)
    {
        var builder = new EventBuilder()
            .WithName(name)
            .WithStartTime(_eventTime)
            .WithStatus(EventSyncStatus.Ready)
            .WithGames(games);
        if (series is not null)
            builder.WithSeries(series);

        return builder.Build();
    }

    private async Task<IReadOnlyList<RecommendationDto>> GetRecommendationsAsync()
    {
        using var client = Fixture.Factory.CreateClient();
        var url = QueryHelpers.AddQueryString("/recommendation/events", new Dictionary<string, string?>
        {
            ["from"] = _eventTime.AddDays(-14).ToString("O", CultureInfo.InvariantCulture),
            ["to"] = _eventTime.AddDays(1).ToString("O", CultureInfo.InvariantCulture)
        });
        var result = await client.GetFromJsonAsync<RecommendationResponse>(url);
        Assert.NotNull(result);
        return result.Events;
    }
}
