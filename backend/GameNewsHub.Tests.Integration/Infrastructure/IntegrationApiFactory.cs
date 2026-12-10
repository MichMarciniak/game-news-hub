using GameNewsHub.Api.BackgroundServices.Cache;
using GameNewsHub.Api.BackgroundServices.FollowCounter;
using GameNewsHub.Api.Features.Steam;
using GameNewsHub.Api.Services.FollowSnapshot;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GameNewsHub.Tests.Integration.Infrastructure;

public sealed class IntegrationApiFactory(IConfiguration configuration) : WebApplicationFactory<SteamApiController>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Program reads and validates configuration before building the host.
        builder.ConfigureHostConfiguration(config => config.AddConfiguration(configuration));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");
        builder.ConfigureTestServices(services =>
        {
            var workers = services.Where(descriptor =>
                descriptor.ServiceType == typeof(IHostedService) &&
                (descriptor.ImplementationType == typeof(CountFollowsBackgroundService) ||
                 descriptor.ImplementationType == typeof(SnapshotBackgroundService) ||
                 descriptor.ImplementationType == typeof(IdfCacheRefreshService))).ToArray();

            foreach (var worker in workers)
                services.Remove(worker);
        });
    }
}
