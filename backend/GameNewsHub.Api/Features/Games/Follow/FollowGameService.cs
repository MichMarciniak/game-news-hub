using ErrorOr;
using GameNewsHub.Api.Features.Shared;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameNewsHub.Api.Features.Games.Follow;

public class FollowGameService : IFollowService<Game>
{
    private readonly AppDbContext _context;
    private readonly ILogger<FollowGameService> _logger;

    public FollowGameService(AppDbContext context, ILogger<FollowGameService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ErrorOr<Success>> Follow(int userId, int entityId)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return Error.NotFound("User.NotFound", $"User with id {userId} does not exist");

        var game = await _context.Games.FindAsync(entityId);
        if (game == null) return Error.NotFound("Game.NotFound", $"Game with id {entityId} does not exist");

        var isFollowing = await _context.Entry(user)
            .Collection(u => u.FollowedGames)
            .Query()
            .AnyAsync(item => item.Id == entityId);

        if (!isFollowing)
        {
            user.FollowedGames.Add(game);
            await _context.SaveChangesAsync();
        }

        return Result.Success;
    }

    public async Task<ErrorOr<Success>> Unfollow(int userId, int entityId)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return Error.NotFound("User.NotFound", $"User with id {userId} does not exist");

        var game = await _context.Games.FindAsync(entityId);
        if (game == null) return Error.NotFound("Game.NotFound", $"Game with id {entityId} does not exist");

        await _context.Entry(user)
            .Collection(u => u.FollowedGames)
            .Query()
            .Where(item => item.Id == entityId)
            .LoadAsync();

        if (user.FollowedGames.Contains(game))
        {
            user.FollowedGames.Remove(game);
            await _context.SaveChangesAsync();
        }

        return Result.Success;
    }

    public async Task<ErrorOr<Success>> FollowBatch(int userId, List<int> gameIds)
    {
        if (gameIds == null || !gameIds.Any())
        {
            return Result.Success;
        }
        
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
        
        if (user == null) return Error.NotFound("User.NotFound", $"User with id {userId} does not exist");


        var distinctGameIds = gameIds.Distinct().ToList();

        var existingGames = await _context.Games
            .Where(g => distinctGameIds.Contains(g.Id))
            .ToListAsync();

        if (!existingGames.Any())
        {
            return Result.Success;
        }

        var currentFollowedIds = await _context.Entry(user)
            .Collection(u => u.FollowedGames)
            .Query()
            .Where(g => distinctGameIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToHashSetAsync();
        var gamesToFollow = existingGames
            .Where(g => !currentFollowedIds.Contains(g.Id))
            .ToList();

        if (gamesToFollow.Any())
        {
            foreach (var game in gamesToFollow)
            {
                user.FollowedGames.Add(game);
            }

            await _context.SaveChangesAsync();
        }

        return Result.Success;
    }
}