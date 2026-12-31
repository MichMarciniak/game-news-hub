using GameNewsHub.Api.Features.Auth;
using GameNewsHub.Api.Features.Admin;
using GameNewsHub.Api.Features.Events;
using GameNewsHub.Api.Features.Games;
using GameNewsHub.Api.Features.Genres;
using GameNewsHub.Api.Features.Platforms;
using GameNewsHub.Api.Features.Recommendations;
using GameNewsHub.Api.Features.Shared.Email;
using GameNewsHub.Api.Features.Steam;
using GameNewsHub.Api.Features.Users;

namespace GameNewsHub.Api.Features;

public static class FeaturesRegistration
{
    public static IServiceCollection AddFeatureServices(this IServiceCollection services)
    {
        services.AddGameServices();
        services.AddGenreServices();
        services.AddUsersServices();
        services.AddEventServices();
        services.AddPlatformServices();
        services.AddAuthServices();
        services.AddEmailServices();
        services.AddSteamServices();
        services.AddRecommendationServices();
        services.AddScoped<AdminService>();
        return services;
    }
}
