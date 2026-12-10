using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace GameNewsHub.Tests.Integration.External;

public sealed class IgdbMockServer : IDisposable
{
    public WireMockServer Server { get; } = WireMockServer.Start();
    public string BaseUrl => Server.Urls[0];
    public string TokenUrl => $"{BaseUrl}/oauth2/token";

    public IRequestBuilder StubPost(string path, string queryFragment, object response)
    {
        var request = Request.Create().WithPath(path).UsingPost()
            .WithBody(new WildcardMatcher($"*{queryFragment}*"));
        Server.Given(request).RespondWith(Response.Create().WithBodyAsJson(response));
        return request;
    }

    public void Reset()
    {
        Server.Reset();
        Server.Given(Request.Create().WithPath("/oauth2/token").UsingPost())
            .RespondWith(Response.Create().WithBodyAsJson(new
            {
                access_token = "igdb-test-token",
                expires_in = 3600,
                token_type = "bearer"
            }));
    }

    public void Dispose() => Server.Dispose();
}
