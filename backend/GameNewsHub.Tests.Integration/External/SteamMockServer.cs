using System.Globalization;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace GameNewsHub.Tests.Integration.External;

public sealed class SteamMockServer : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    public string BaseUrl => _server.Urls[0];

    public void StubOwnedGames(ulong steamId, params (ulong AppId, long PlaytimeMinutes)[] games)
    {
        _server.Given(Request.Create()
                .WithPath("/IPlayerService/GetOwnedGames/v0001/")
                .UsingGet()
                .WithParam("steamid", steamId.ToString(CultureInfo.InvariantCulture)))
            .RespondWith(Response.Create().WithBodyAsJson(new
            {
                response = new
                {
                    game_count = games.Length,
                    games = games.Select(game => new { appid = game.AppId, playtime_forever = game.PlaytimeMinutes }).ToArray()
                }
            }));
    }

    public void StubWishlist(params ulong[] appIds)
    {
        _server.Given(Request.Create().WithPath("/IWishlistService/GetWishlist/v0001/").UsingGet())
            .RespondWith(Response.Create().WithBodyAsJson(new
            {
                response = new { items = appIds.Select(appId => new { appid = appId }).ToArray() }
            }));
    }

    public void StubUnavailable(string path)
    {
        _server.Given(Request.Create().WithPath(path).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(503));
    }

    public void StubValidOpenId()
    {
        _server.Given(Request.Create()
                .WithPath("/openid/login")
                .UsingPost()
                .WithBody(new WildcardMatcher("*openid.mode=check_authentication*")))
            .RespondWith(Response.Create().WithBody("is_valid:true\n"));
    }

    public void Reset() => _server.Reset();

    public void Dispose() => _server.Dispose();
}
