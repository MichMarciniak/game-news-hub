using System.Net;
using System.Text.Json;
using ErrorOr;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Contracts.User;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.External.Igdb.Client;
using GameNewsHub.External.Igdb.Dtos;
using GameNewsHub.External.Steam.Client;
using GameNewsHub.Sync.Core.Games;
using Microsoft.EntityFrameworkCore;

namespace GameNewsHub.Api.Features.Steam;

public class SteamService
{
    internal const string UnavailableErrorCode = "Steam.Unavailable";

    private readonly AppDbContext _context;
    private readonly SteamApiClient _apiClient;
    private readonly ILogger<SteamService> _logger;
    private readonly IGameSyncService _gameSyncService;

    public SteamService(
        AppDbContext context,
        SteamApiClient steamApiClient,
        ILogger<SteamService> logger,
        IGameSyncService gameSyncService
    )
    {
        _context = context;
        _apiClient = steamApiClient;
        _logger = logger;
        _gameSyncService = gameSyncService;
    }

    public async Task<ErrorOr<SteamGameWrapperDto>> ImportOwnedGames(int userId)
    {
        var userResult = await  ValidateUserSteamIdAsync(userId);
        if (userResult.IsError) return userResult.Errors;

        var ownedGames = await ReadFromSteamAsync(() => _apiClient.GetOwnedGamesAsync(userResult.Value));
        if (ownedGames.IsError) return ownedGames.Errors;

        var gameList = ownedGames.Value.Response?.Games ?? [];
        if (gameList.Count == 0)
        {
            return new SteamGameWrapperDto();
        }

        var steamAppIds = gameList.Select(g => g.AppId).ToList();

        var (allGames, igdbUnavailable) = await GetOrSyncGamesBySteamIdsAsync(steamAppIds);

        var ownedGamesLookup = gameList
            .GroupBy(g => g.AppId)
            .ToDictionary(g => g.Key, g => g.First());

        var games = allGames 
            .Where(g => ownedGamesLookup.ContainsKey(g.SteamAppId!.Value))
            .Select(g =>
                {
                    var steamData = ownedGamesLookup[g.SteamAppId!.Value];
                    return new SteamGameDto
                    {
                        Id = g.Id,
                        SteamAppId = g.SteamAppId!.Value,
                        Title = g.Title,
                        CoverUrl = g.CoverUrl,
                        PlaytimeForeverMinutes = steamData.PlaytimeForeverMinutes,
                        LastPlayed =
                            DateTimeOffset.FromUnixTimeSeconds(steamData.RtimeLastPlayedUnixSeconds)
                    };
                })
            .ToList();
        
        _logger.LogInformation("User {UserId} imported owned games", userId);

        return new SteamGameWrapperDto
        {
            Requested = steamAppIds.Count,
            Found = games.Count,
            Games = games,
            IgdbUnavailable = igdbUnavailable
        };

    }

    public async Task<ErrorOr<WishlistDto>> ImportWishlist(int userId)
    {
        var userResult = await  ValidateUserSteamIdAsync(userId);
        if (userResult.IsError) return userResult.Errors;

        var wishlist = await ReadFromSteamAsync(() => _apiClient.GetWishlistAsync(userResult.Value));
        if (wishlist.IsError) return wishlist.Errors;

        var gameList = wishlist.Value.Response?.Items ?? [];
        if (gameList.Count == 0)
        {
            return new WishlistDto
            {
                ImportedCount = 0,
                AllCount = 0
            };
        }

        var steamAppIds = gameList.Select(g => g.AppId).Distinct().ToList();

        var (allGames, igdbUnavailable) = await GetOrSyncGamesBySteamIdsAsync(steamAppIds);
        
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Error.NotFound("User not found");

        var gameIds = allGames.Select(g => g.Id).ToArray();
        var wishlistedIds = await _context.Entry(user)
            .Collection(u => u.WishlistedGames)
            .Query()
            .Where(g => gameIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync();
        var newGames = allGames.ExceptBy(wishlistedIds, g => g.Id).ToList();

        foreach (var game in newGames)
        {
            user.WishlistedGames.Add(game);
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("User {UserId} imported wishlist", userId);

        return new WishlistDto
        {
            ImportedCount = newGames.Count,
            AllCount = steamAppIds.Count,
            IgdbUnavailable = igdbUnavailable
        };
    }
    
    private async Task<ErrorOr<string>> ValidateUserSteamIdAsync(int userId)
    {
        var user = await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new { SteamId = u.SteamProfile == null ? (ulong?)null : u.SteamProfile.SteamId })
            .FirstOrDefaultAsync();
        
        if (user == null)
        {
            return Error.NotFound("User not found");
        }

        if (user.SteamId is not { } steamId)
        {
            return Error.Failure("Account is not connected to steam");
        }

        return steamId.ToString();
    }
    private async Task<ErrorOr<T>> ReadFromSteamAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception) when (exception is JsonException or IOException
            or OperationCanceledException { InnerException: TimeoutException }
            or HttpRequestException
            {
                StatusCode: null or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
                    or >= HttpStatusCode.InternalServerError
            })
        {
            _logger.LogWarning(exception, "Steam import request failed");
            return Error.Custom(StatusCodes.Status503ServiceUnavailable, UnavailableErrorCode,
                "Steam api unavailable. Try again later.");
        }
    }

    private async Task<(List<Game> Games, bool IgdbUnavailable)> GetOrSyncGamesBySteamIdsAsync(List<ulong> steamAppIds)
    {
        var dbGames = await _context.Games
            .Where(g => g.SteamAppId.HasValue && steamAppIds.Contains(g.SteamAppId.Value))
            .ToListAsync();

        var dbSteamAppIds = dbGames
            .Select(g => g.SteamAppId!.Value)
            .ToHashSet();

        var missingSteamIds = steamAppIds
            .Where(id => !dbSteamAppIds.Contains(id))
            .Select(id => id.ToString())
            .ToList();

        if (missingSteamIds.Count == 0)
            return (dbGames.DistinctBy(game => game.SteamAppId).ToList(), false);

        try
        {
            var imported = await _gameSyncService.ImportByExternalIdsAsync(missingSteamIds, ExternalGameSource.Steam);
            var games = dbGames.Concat(imported)
                .Where(game => game.SteamAppId.HasValue)
                .DistinctBy(game => game.SteamAppId)
                .ToList();
            return (games, false);
        }
        catch (IgdbUnavailableException exception)
        {
            _logger.LogWarning(exception, "IGDB unavailable during Steam import. Returning catalog games");
            return (dbGames.DistinctBy(game => game.SteamAppId).ToList(), true);
        }
    }


}
