namespace GameNewsHub.External.Igdb.Client;

internal sealed class IgdbRateLimitHandler(IgdbRequestLimiter limiter) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        limiter.SendAsync(() => base.SendAsync(request, cancellationToken), cancellationToken);
}
