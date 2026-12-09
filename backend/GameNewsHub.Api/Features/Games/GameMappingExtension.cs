using GameNewsHub.Contracts.Games;
using GameNewsHub.Contracts.Platforms;
using GameNewsHub.Data.Entities;
using Riok.Mapperly.Abstractions;

namespace GameNewsHub.Api.Features.Games;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class GameMapper
{
    [MapProperty(nameof(Game.ChildGames), nameof(GameDetailDto.Addons))]
    [MapperIgnoreTarget(nameof(GameDetailDto.PlatformGroups))]
    public static partial GameDetailDto ToDetailDto(Game source);

    public static partial GameListItemDto ToListItemDto(Game source);
    public static partial IQueryable<GameListItemDto> ProjectToListItemDto(this IQueryable<Game> query);

    public static partial ParentGameDto ToParentGameDto(Game source);

    internal static partial IQueryable<GameDetailsWithPlatforms> ProjectToDetailWithPlatforms(this IQueryable<Game> query);

    [MapPropertyFromSource(nameof(GameDetailsWithPlatforms.Details))]
    private static partial GameDetailsWithPlatforms MapDetailsWithPlatforms(Game source);

    [MapPropertyFromSource(nameof(GamePlatform.Platform))]
    private static partial GamePlatform MapPlatform(Platform source);

    internal sealed record GameDetailsWithPlatforms(GameDetailDto Details, List<GamePlatform> Platforms);
    internal sealed record GamePlatform(int PlatformGroupId, string PlatformGroupName, PlatformDto Platform);
}
