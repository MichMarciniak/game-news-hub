using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.External.Igdb.Dtos;
using GameNewsHub.Sync.Core.Genres;
using GameNewsHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameNewsHub.Tests.Integration.Sync.Genres;

public class GenreSyncTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task GenreSync_InsertsOnlyMissingIgdbIdsAndReusesThemOnRerun()
    {
        var existing = new Genre { IgdbId = 12, Name = "Existing RPG" };
        await SaveAsync(existing);
        var incoming = new List<IgdbGenreResponse>
        {
            new() { IgdbId = 12, Name = "RPG from IGDB" },
            new() { IgdbId = 15, Name = "Strategy" }
        };

        var first = await ResolveGenresAsync(incoming);
        var second = await ResolveGenresAsync(incoming);

        Assert.Equal(existing.Id, first[12]);
        Assert.Equal(first[15], second[15]);
        Assert.Equal(2, second.Count);
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Genres.AsNoTracking().ToDictionaryAsync(genre => genre.IgdbId);
        Assert.Equal(2, saved.Count);
        Assert.Equal("Existing RPG", saved[12].Name);
        Assert.Equal("Strategy", saved[15].Name);
    }

    private async Task<Dictionary<int, int>> ResolveGenresAsync(List<IgdbGenreResponse> incoming)
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var genres = await scope.ServiceProvider.GetRequiredService<IGenreSyncService>().GetOrCreateBatchAsync(incoming);
        return genres.ToDictionary(genre => genre.IgdbId, genre => genre.Id);
    }
}
