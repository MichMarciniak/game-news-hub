using System.Net.Http.Json;
using System.Text.Json;
using GameNewsHub.External.Igdb.Auth;
using GameNewsHub.External.Igdb.Dtos;
using Microsoft.Extensions.Logging;

namespace GameNewsHub.External.Igdb.Client;

public class IgdbClient : IIgdbClient
{
    private readonly IgdbAuthService _authService;
    private readonly HttpClient _httpClient;
    private readonly ILogger<IgdbClient> _logger;
    
    public IgdbClient(
        HttpClient httpClient, 
        IgdbAuthService authService, 
        ILogger<IgdbClient> logger
        )
    {
        _httpClient = httpClient;
        _authService = authService;
        _logger = logger;
    }
    
    public async Task<List<IgdbDiscoverEventDto>> GetEventsFromIgdb(long from, long to)
    {
        const int pageSize = 500;
        var events = new List<IgdbDiscoverEventDto>();
        var lastId = 0;
        while (true)
        {
            // A unique cursor keeps events with identical start times on distinct pages.
            var query = new QueryBuilder()
                .Fields(IgdbFields.DiscoveryEvents)
                .Where($"start_time >= {from} & start_time <= {to} & id > {lastId}")
                .Sort("id")
                .Limit(pageSize)
                .ToString();

            _logger.LogInformation("Query: {Query}", query);
            var page = await SendRequestAsync<IgdbDiscoverEventDto>(query, "events");
            events.AddRange(page);
            if (page.Count < pageSize)
                return events.OrderBy(e => e.StartTime).ToList();

            if (page[^1].IgdbId <= lastId)
                throw new InvalidDataException("IGDB event pagination did not advance.");

            lastId = page[^1].IgdbId;
        }
    }

    public async Task<List<IgdbGameDto>> UpdateMissingGames(IEnumerable<int> gameIds)
    {
        var games = await FetchInChunkAsync<int, IgdbGameDto>(gameIds, async chunk =>
        {
            var ids = string.Join(",", chunk);
            var query = new QueryBuilder()
                .Fields(IgdbFields.FullGames)
                .Where($"id = ({ids})")
                .Limit(chunk.Count())
                .ToString();
            _logger.LogInformation("Query: {query}", query);
            
            return await SendRequestAsync<IgdbGameDto>(query, "games");
        }, chunkSize: 200);

        return games;
    }

    public async Task<List<ExternalIdToIgdbIdDto>> MapExternalGameIdToIgdbId(IEnumerable<string> gameIds, ExternalGameSource source)
    {
        var games = await FetchInChunkAsync<string, ExternalIdToIgdbIdDto>(gameIds, async chunk =>
        {
            var ids = string.Join(",", chunk.Select(id => $"\"{id}\""));
            _logger.LogInformation(ids);
            var query = new QueryBuilder()
                .Fields("game, uid")
                .Where($"uid = ({ids}) & external_game_source = {(int)source}") // 1 - steam
                .Limit(chunk.Count())
                .ToString();
            
            return await SendRequestAsync<ExternalIdToIgdbIdDto>(query, "external_games");
        }, chunkSize: 200);
        return games;
    }
    
    public async Task<List<IgdbFullEventDto>> UpdateEventsFromIgdb(IEnumerable<int> eventIds)
    {
        var events = await FetchInChunkAsync<int, IgdbFullEventDto>(eventIds, async chunk =>
        {
            var ids = String.Join(",", chunk);
            var query = new QueryBuilder()
                .Fields(IgdbFields.FullEvents)
                .Where($"id = ({ids})")
                .Limit(chunk.Count())
                .ToString();
            _logger.LogInformation("Query: {query}", query);

            return await SendRequestAsync<IgdbFullEventDto>(query, "events");
        }, chunkSize: 200);

        return events;
    }

    // auto chunking magic
    private async Task<List<TResult>> FetchInChunkAsync<TId, TResult>(
        IEnumerable<TId> ids,
        Func<IEnumerable<TId>, Task<List<TResult>>> fetchAction,
        int chunkSize = 200)
    {
        if (ids == null || !ids.Any()) return new List<TResult>();

        var results = new List<TResult>();
        foreach (var chunk in ids.Chunk(chunkSize))
        {
            var chunkResult = await fetchAction(chunk);
            results.AddRange(chunkResult);
        }

        return results;
    }

    private async Task<List<T>> SendRequestAsync<T>(string query, string url)
    {
        try
        {
            return await SendAuthenticatedRequestAsync<T>(query, url);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or IOException
            or OperationCanceledException { InnerException: TimeoutException })
        {
            throw new IgdbUnavailableException(exception);
        }
    }

    private async Task<List<T>> SendAuthenticatedRequestAsync<T>(string query, string url)
    {
        var token = await _authService.GetAccessTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(query)
        };
        request.Headers.Add("Authorization", $"Bearer {token}");
        
        
        _logger.LogInformation($"Sending IGDB request to {url}");
        using var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError(error);
            throw new HttpRequestException($"IGDB API Error: {error}");
        }

        return await response.Content.ReadFromJsonAsync<List<T>>()
            ?? throw new JsonException("IGDB returned an empty JSON response.");
    }
    
    
}
