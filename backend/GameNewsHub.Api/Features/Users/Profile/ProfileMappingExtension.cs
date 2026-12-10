using GameNewsHub.Contracts.User;
using GameNewsHub.Data.Entities;
using Riok.Mapperly.Abstractions;

namespace GameNewsHub.Api.Features.Users.Profile;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ProfileMapper
{
    [MapProperty(nameof(AppUser.Name), nameof(ProfileDto.Username))]
    [MapPropertyFromSource(nameof(ProfileDto.Settings))]
    [MapperIgnoreTarget(nameof(ProfileDto.IsSteamConnected))]
    [MapperIgnoreTarget(nameof(ProfileDto.IsGoogleConnected))]
    [MapperIgnoreTarget(nameof(ProfileDto.IsAdmin))]
    public static partial ProfileDto ToDto(AppUser source);

    [MapProperty(nameof(AppUser.Name), nameof(FullProfileDto.Username))]
    [MapProperty(nameof(AppUser.FollowedEvents), nameof(FullProfileDto.Events))]
    [MapProperty(nameof(AppUser.FollowedGames), nameof(FullProfileDto.Games))]
    [MapProperty(nameof(AppUser.FollowedGenres), nameof(FullProfileDto.Genres))]
    [MapProperty(nameof(AppUser.FollowedPlatformGroups), nameof(FullProfileDto.PlatformGroups))]
    [MapProperty(nameof(AppUser.WishlistedGames), nameof(FullProfileDto.Wishlist))]
    [MapPropertyFromSource(nameof(FullProfileDto.Settings))]
    [MapperIgnoreTarget(nameof(FullProfileDto.IsSteamConnected))]
    [MapperIgnoreTarget(nameof(FullProfileDto.IsGoogleConnected))]
    [MapperIgnoreTarget(nameof(FullProfileDto.IsAdmin))]
    public static partial FullProfileDto ToFullDto(AppUser source);

    internal static partial IQueryable<FullProfileWithUser> ProjectToFullProfileWithUser(this IQueryable<AppUser> query);

    [MapPropertyFromSource(nameof(FullProfileWithUser.User))]
    [MapPropertyFromSource(nameof(FullProfileWithUser.Profile))]
    private static partial FullProfileWithUser MapFullProfileWithUser(AppUser source);

    internal sealed record FullProfileWithUser(AppUser User, FullProfileDto Profile);

    public static partial SettingsDto ToSettingsDto(AppUser source);
}