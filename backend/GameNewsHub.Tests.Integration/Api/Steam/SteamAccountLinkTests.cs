using System.Net;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Tests.Integration.Infrastructure;
using GameNewsHub.Tests.Integration.TestData;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GameNewsHub.Tests.Integration.Api.Steam;

public class SteamAccountLinkTests(IntegrationTestFixture fixture) : BaseIntegrationTest(fixture)
{
    [Fact]
    public async Task Callback_WhenSteamIdBelongsToAnotherUser_RejectsLink()
    {
        const ulong steamId = 76561198000000001;
        var existingOwner = new AppUser
        {
            Id = 2,
            UserName = "steam-account-owner",
            CreatedAt = DateTimeOffset.UtcNow,
            SteamProfile = new SteamProfile { SteamId = steamId, AppUserId = 2 }
        };
        var signedInUser = TestUser.Create();
        await SaveAsync(signedInUser, existingOwner);
        Fixture.Steam.StubValidOpenId();

        using var client = Fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var callback = QueryHelpers.AddQueryString("/steam/auth/callback", "openid.claimed_id",
            $"https://steamcommunity.com/openid/id/{steamId}");
        using var request = new HttpRequestMessage(HttpMethod.Get, callback);
        request.Headers.Add("Cookie", await CreateApplicationCookieAsync(signedInUser));
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var redirect = response.Headers.Location;
        Assert.NotNull(redirect);
        var target = new Uri(client.BaseAddress!, redirect);
        Assert.EndsWith("/me", target.AbsolutePath, StringComparison.Ordinal);
        var query = QueryHelpers.ParseQuery(target.Query);
        Assert.Equal("error", query["steam"].ToString());
        Assert.Equal("SteamAccountAlreadyLinked", query["code"].ToString());

        await using var scope = Fixture.SyncServices.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var currentUser = await context.Users.SingleAsync(user => user.Id == TestUser.Id);
        Assert.Null(currentUser.SteamProfileId);
        var profile = await context.Set<SteamProfile>().SingleAsync();
        Assert.Equal(existingOwner.Id, profile.AppUserId);
        Assert.Equal(existingOwner.SteamProfile!.Id, profile.Id);
        Assert.Equal(steamId, profile.SteamId);
    }

    private async Task<string> CreateApplicationCookieAsync(AppUser user)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var signInManager = services.GetRequiredService<SignInManager<AppUser>>();
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        var cookie = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        var now = DateTimeOffset.UtcNow;
        var properties = new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = now.AddMinutes(5) };
        var ticket = new AuthenticationTicket(principal, properties, IdentityConstants.ApplicationScheme);

        return $"{cookie.Cookie.Name}={cookie.TicketDataFormat.Protect(ticket)}";
    }
}
