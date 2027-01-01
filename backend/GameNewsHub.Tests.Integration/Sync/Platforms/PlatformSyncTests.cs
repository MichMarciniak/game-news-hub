using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.External.Igdb.Dtos;
using GameNewsHub.Sync.Core.Platforms;
using GameNewsHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameNewsHub.Tests.Integration.Sync.Platforms;

public class PlatformSyncTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task PlatformSync_GroupsNewPlatformsAndKeepsExistingAssignments()
    {
        var existing = new Platform
        {
            IgdbId = 6, Name = "Catalog Windows", PlatformGroup = new PlatformGroup { Name = "Custom group" }
        };
        await SaveAsync(existing);
        (int Id, string Name, string Group)[] sample =
        [
            (6, "Windows", "Custom group"),
            (3, "Linux", "PC"),
            (14, "Mac", "PC"),
            (167, "PlayStation 5", "PlayStation"),
            (46, "PS Vita", "PlayStation"),
            (169, "Xbox Series", "Xbox"),
            (130, "Nintendo Switch", "Nintendo"),
            (34, "Android", "Mobile"),
            (999, "Unrecognized platform", "Other")
        ];
        var incoming = sample.Select(item => new IgdbPlatformResponse { IgdbId = item.Id, Name = item.Name }).ToList();

        var first = await ResolvePlatformsAsync(incoming);
        var second = await ResolvePlatformsAsync(incoming);

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Platforms.AsNoTracking().Include(platform => platform.PlatformGroup)
            .ToDictionaryAsync(platform => platform.IgdbId);
        Assert.Equal(sample.Length, saved.Count);
        foreach (var item in sample)
        {
            Assert.Equal(item.Group, saved[item.Id].PlatformGroup.Name);
            Assert.Equal(first[item.Id], second[item.Id]);
        }

        Assert.Equal(existing.Id, saved[6].Id);
        Assert.Equal("Catalog Windows", saved[6].Name);
        Assert.Equal(saved[3].PlatformGroupId, saved[14].PlatformGroupId);
    }

    private async Task<Dictionary<int, int>> ResolvePlatformsAsync(List<IgdbPlatformResponse> incoming)
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var platforms = await scope.ServiceProvider.GetRequiredService<IPlatformSyncService>().GetOrCreateBatchAsync(incoming);
        return platforms.ToDictionary(platform => platform.IgdbId, platform => platform.Id);
    }
}
