using GameNewsHub.Data;
using Microsoft.Extensions.DependencyInjection;

namespace GameNewsHub.Tests.Integration.Infrastructure;

[Collection("integration")]
public abstract class BaseIntegrationTest(IntegrationTestFixture fixture) : IAsyncLifetime
{
    protected IntegrationTestFixture Fixture { get; } = fixture;

    public Task InitializeAsync() => Fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task SaveAsync(params object[] entities)
    {
        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }
}
