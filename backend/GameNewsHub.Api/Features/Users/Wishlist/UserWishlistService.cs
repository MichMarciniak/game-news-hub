using ErrorOr;
using GameNewsHub.Api.Features.Games;
using GameNewsHub.Contracts;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Data;
using Microsoft.EntityFrameworkCore;

namespace GameNewsHub.Api.Features.Users.Wishlist;

public class UserWishlistService
{
    private readonly AppDbContext _context;

    public UserWishlistService(
        AppDbContext context
    )
    {
        _context = context;
    }
    
    public async Task<ErrorOr<List<GameListItemDto>>> GetWishlist(int userId)
    {
        var wishlistedGames = await _context.Users
            .Where(u => u.Id == userId)
            .SelectMany(u => u.WishlistedGames)
            .ProjectToListItemDto()
            .ToListAsync();

        return wishlistedGames;
    }

    public async Task<ErrorOr<Success>> AddGameToWishlist(int userId, int gameId)
    {
        var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == gameId);
        if (game == null)
        {
            return Error.NotFound("Game.NotFound", "Game not found");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return Error.NotFound("User.NotFound", "User not found");
        }
        
        var wishlistContainsGame = await _context.Entry(user)
            .Collection(u => u.WishlistedGames)
            .Query()
            .AnyAsync(g => g.Id == gameId);

        if (!wishlistContainsGame)
        {
            user.WishlistedGames.Add(game);
            await _context.SaveChangesAsync();
        }
        return Result.Success;
    }

    public async Task<ErrorOr<Success>> RemoveGameFromWishlist(int userId, int gameId)
    {
        var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == gameId);
        if (game == null)
        {
            return Error.NotFound("Game.NotFound", "Game not found");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return Error.NotFound("User.NotFound", "User not found");
        }

        await _context.Entry(user)
            .Collection(u => u.WishlistedGames)
            .Query()
            .Where(g => g.Id == gameId)
            .LoadAsync();

        if (user.WishlistedGames.Remove(game))
        {
            await _context.SaveChangesAsync();
        }

        return Result.Success;
    }
}