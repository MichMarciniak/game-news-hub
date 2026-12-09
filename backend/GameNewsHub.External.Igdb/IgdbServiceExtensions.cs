using System.Net;
using GameNewsHub.External.Igdb.Auth;
using GameNewsHub.External.Igdb.Client;
using GameNewsHub.External.Igdb.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace GameNewsHub.External.Igdb;

public static class IgdbServiceExtensions
{ 
    public static IServiceCollection AddIgdbServices(
        this IServiceCollection services,
        IgdbOptions igdbOptions 
    )
    {
        services.AddSingleton<IgdbAuthService>();
        services.AddSingleton(_ => new IgdbRequestLimiter(igdbOptions.RateLimit));
        services.AddTransient<IgdbRateLimitHandler>();

        var clientBuilder = services.AddHttpClient<IIgdbClient, IgdbClient>(client =>
        {
            client.BaseAddress = new Uri(igdbOptions.BaseUrl);
            client.DefaultRequestHeaders.Add("Client-ID", igdbOptions.ClientId);
        });
        clientBuilder.AddResilienceHandler("igdb-rate-limit-retry", pipeline => pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            ShouldHandle = static args => ValueTask.FromResult(args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests),
            MaxRetryAttempts = 1,
            ShouldRetryAfterHeader = true,
            Delay = TimeSpan.FromSeconds(1),
            UseJitter = true
        }));
        clientBuilder.AddHttpMessageHandler<IgdbRateLimitHandler>();

        return services;
    }
}
