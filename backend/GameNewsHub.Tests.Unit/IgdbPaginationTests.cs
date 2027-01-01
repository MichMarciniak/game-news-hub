using System.Net;
using System.Net.Http.Json;
using GameNewsHub.External.Igdb.Auth;
using GameNewsHub.External.Igdb.Client;
using GameNewsHub.External.Igdb.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GameNewsHub.Tests.Unit;

public class IgdbPaginationTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(499, 1)]
    [InlineData(500, 2)]
    [InlineData(501, 2)]
    [InlineData(1000, 3)]
    [InlineData(1001, 3)]
    public async Task DiscoveryReadsAllPagesAndReturnsChronologicalEvents(int count, int requests)
    {
        var handler = new EventHandlerStub(count);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://igdb.test/") };
        var options = Options.Create(new IgdbOptions
        {
            TokenUrl = "token", ClientId = "test", ClientSecret = "test", BaseUrl = http.BaseAddress.ToString()
        });
        var auth = new IgdbAuthService(options, http, NullLogger<IgdbAuthService>.Instance);
        var client = new IgdbClient(http, auth, NullLogger<IgdbClient>.Instance);

        var events = await client.GetEventsFromIgdb(10, 20);

        Assert.Equal(requests, handler.Pages);
        Assert.Equal(Enumerable.Range(1, count).Select(i => i * 2), events.Select(e => e.IgdbId).Order());
        Assert.Equal(events.OrderBy(e => e.StartTime).Select(e => e.IgdbId), events.Select(e => e.IgdbId));
    }

    private sealed class EventHandlerStub(int count) : HttpMessageHandler
    {
        public int Pages { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath == "/token")
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { access_token = "test", expires_in = 3600 })
                };

            var query = await request.Content!.ReadAsStringAsync(token);
            var offset = Pages++ * 500;
            Assert.Contains($"start_time >= 10 & start_time <= 20 & id > {offset * 2};", query);
            Assert.Contains("sort id asc;", query);
            Assert.Contains("limit 500;", query);
            var page = Enumerable.Range(1, count).Skip(offset).Take(500)
                .Select(i => new { id = i * 2, start_time = i % 3 == 0 ? 10 : 20 });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(page) };
        }
    }
}
