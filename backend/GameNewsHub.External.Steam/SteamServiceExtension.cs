using System.Net;
using GameNewsHub.External.Steam.Client;
using GameNewsHub.External.Steam.Options;
using GameNewsHub.Hosting.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace GameNewsHub.External.Steam;

public static class SteamServiceExtension
{

    public static IServiceCollection AddSteamServices(
        this IServiceCollection services,
        IConfiguration configuration
        )
    {
        var steamOptions = services.AddValidatedOptions<SteamOptions>(configuration);
        
        
        services.AddHttpClient<SteamApiClient>(client =>
        {
            client.BaseAddress = new Uri(steamOptions.ApiUrl);
        }).AddResilienceHandler("steam-rate-limit-retry", pipeline => pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            ShouldHandle = static args => ValueTask.FromResult(args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests),
            MaxRetryAttempts = 1,
            ShouldRetryAfterHeader = true,
            Delay = TimeSpan.FromSeconds(1),
            UseJitter = true
        }));
        services.AddHttpClient<SteamAuthClient>(client =>
        {
            client.BaseAddress = new Uri(steamOptions.AuthUrl);
        });

        return services;
    }
}
