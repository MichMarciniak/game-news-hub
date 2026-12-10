using ErrorOr;
using GameNewsHub.Api.Extensions;
using GameNewsHub.Contracts.Games;
using GameNewsHub.Contracts.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameNewsHub.Api.Features.Steam;

[ApiController]
[Route("steam")]
[Authorize]
public class SteamApiController : ControllerBase
{
    private readonly SteamService _steamService;

    public SteamApiController(
        SteamService steamService
    )
    {
        _steamService = steamService;
    }

    [HttpGet("import/games")]
    [EnableRateLimiting("SteamApi")]
    [ProducesResponseType<SteamGameWrapperDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SteamGameWrapperDto>> GetGamesFromSteam()
    {
        var userId = User.GetId();
        var result = await _steamService.ImportOwnedGames(userId);
        return ToImportResult(result);
    }

    [HttpGet("import/wishlist")]
    [EnableRateLimiting("SteamApi")]
    [ProducesResponseType<WishlistDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<WishlistDto>> GetWishlistFromSteam()
    {
        var userId = User.GetId();
        var result = await _steamService.ImportWishlist(userId);
        return ToImportResult(result);
    }

    private ActionResult<T> ToImportResult<T>(ErrorOr<T> result)
    {
        if (result.IsError && result.FirstError.Code == SteamService.UnavailableErrorCode)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                type: result.FirstError.Code, detail: result.FirstError.Description);
        }

        return result.ToActionResult(this);
    }
}
