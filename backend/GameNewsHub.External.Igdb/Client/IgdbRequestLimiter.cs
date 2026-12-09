using System.Diagnostics;
using GameNewsHub.External.Igdb.Options;

namespace GameNewsHub.External.Igdb.Client;

internal sealed class IgdbRequestLimiter : IDisposable
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);
    private readonly int _requestsPerSecond;
    private readonly SemaphoreSlim _concurrency;
    private readonly SemaphoreSlim _requestStart = new(1, 1);
    private readonly Queue<long> _requestStarts = new();

    public IgdbRequestLimiter(IgdbRateLimitOptions options)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.RequestsPerSecond);
        _requestsPerSecond = options.RequestsPerSecond;
        _concurrency = new SemaphoreSlim(options.MaxConcurrentRequests, options.MaxConcurrentRequests);
    }

    public async Task<HttpResponseMessage> SendAsync(
        Func<Task<HttpResponseMessage>> send,
        CancellationToken cancellationToken)
    {
        await _concurrency.WaitAsync(cancellationToken);
        try
        {
            var response = await StartRequestAsync(send, cancellationToken);
            try
            {
                // Keep the concurrency slot until the response body has been received.
                await response.Content.LoadIntoBufferAsync(cancellationToken);
                return response;
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }
        finally
        {
            _concurrency.Release();
        }
    }

    private async Task<HttpResponseMessage> StartRequestAsync(
        Func<Task<HttpResponseMessage>> send,
        CancellationToken cancellationToken)
    {
        Task<HttpResponseMessage> pendingResponse;
        await _requestStart.WaitAsync(cancellationToken);
        try
        {
            if (_requestStarts.Count == _requestsPerSecond)
            {
                var oldest = _requestStarts.Peek();
                for (var remaining = Window - Stopwatch.GetElapsedTime(oldest);
                     remaining > TimeSpan.Zero;
                     remaining = Window - Stopwatch.GetElapsedTime(oldest))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(Math.Ceiling(remaining.TotalMilliseconds)), cancellationToken);
                }

                _requestStarts.Dequeue();
            }

            cancellationToken.ThrowIfCancellationRequested();
            _requestStarts.Enqueue(Stopwatch.GetTimestamp());
            pendingResponse = send();
        }
        finally
        {
            _requestStart.Release();
        }

        return await pendingResponse;
    }

    public void Dispose()
    {
        _concurrency.Dispose();
        _requestStart.Dispose();
    }
}
