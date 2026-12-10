using System.Diagnostics;
using GameNewsHub.Api.Features.Shared;
using GameNewsHub.Api.Options;
using GameNewsHub.Contracts.Recommendations;
using GameNewsHub.Data;
using GameNewsHub.Data.Entities;
using GameNewsHub.Recommendation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GameNewsHub.Api.Features.Recommendations;

public class RecommendationService
{
    private readonly UserProfileBuilder _profileBuilder;
    private readonly EventScoringEngine _engine;
    private readonly EventVectorRepresenter _representer;
    private readonly RecMapper _mapper;
    private readonly AppDbContext _context;
    private readonly ILogger<RecommendationService> _logger;
    private readonly RecommendationOptions _options;

    public RecommendationService(
        UserProfileBuilder profileBuilder,
        EventScoringEngine engine,
        EventVectorRepresenter representer,
        RecMapper mapper,
        AppDbContext context,
        ILogger<RecommendationService> logger,
        IOptions<RecommendationOptions> options)
    {
        _profileBuilder = profileBuilder;
        _engine = engine;
        _representer = representer;
        _mapper = mapper;
        _context = context;
        _logger = logger;
        _options = options.Value;
    }

    /// <param name="userId">null = uzytkownik niezalogowany</param>
    /// <param name="from">poczatek zakresu (kalendarz: zwykle poczatek miesiaca)</param>
    /// <param name="to">koniec zakresu</param>
    /// <param name="limit">Maksymalna liczba wyników (null = domyślna z config)</param>
    public async Task<RecommendationResponse> GetRecommendationsAsync(
        int? userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int? limit = null,
        CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var now = DateTimeOffset.UtcNow;

        // ten sam zakres i te same limity co w zwyklej liscie eventow
        var (rangeFrom, rangeTo) = DateCalculator.GetDateRange(from, to);

        var profile = userId.HasValue
            ? await _profileBuilder.BuildProfileAsync(userId.Value, ct)
            : new UserProfileVector { Alpha = 0f };

        // eventy, ktore uzytkownik juz sledzi, nie sa rekomendowane
        var followedEventIds = userId.HasValue
            ? await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .SelectMany(u => u.FollowedEvents)
                .Select(e => e.Id)
                .ToListAsync(ct)
            : new List<int>();

        // kandydaci: eventy zachodzace na zakres (jak w GetEvents)
        var events = await _context.Events
            .AsNoTracking()
            .AsSplitQuery()
            .Where(e => !followedEventIds.Contains(e.Id))
            .Where(e => e.StartTime <= rangeTo)
            .Where(e => (e.EndTime ?? e.StartTime) >= rangeFrom)
            .Select(e => new Event
            {
                Id = e.Id,
                Name = e.Name,
                FollowerCount = e.FollowerCount,
                StartTime = e.StartTime,
                EndTime = e.EndTime,
                EventSeriesId = e.EventSeriesId,
                Games = e.Games.Select(g => new Game
                {
                    Id = g.Id,
                    ParentGameId = g.ParentGameId,
                    Genres = g.Genres.Select(genre => new Genre { Id = genre.Id }).ToList(),
                    Platforms = g.Platforms.Select(platform => new Platform
                    {
                        Id = platform.Id,
                        PlatformGroupId = platform.PlatformGroupId
                    }).ToList()
                }).ToList()
            })
            .ToListAsync(ct);

        if (events.Count == 0)
        {
            return new RecommendationResponse { Personalization = profile.Alpha };
        }

        var eventsById = events.ToDictionary(e => e.Id);

        // sekcja jest per event: trwajace i przyszle -> wagi "upcoming", zakonczone -> "archived"
        var upcoming = events.Where(e => (e.EndTime ?? e.StartTime) > now).ToList();
        var archived = events.Where(e => (e.EndTime ?? e.StartTime) <= now).ToList();

        var upcomingScored = await ScoreGroupAsync(profile, upcoming, isUpcoming: true, ct);
        var archivedScored = await ScoreGroupAsync(profile, archived, isUpcoming: false, ct);

        // Keep only positive scores, including when filling the minimum result count.
        var allScored = upcomingScored.Select(r => (Result: r, IsUpcoming: true))
            .Concat(archivedScored.Select(r => (Result: r, IsUpcoming: false)))
            .Where(x => x.Result.FinalScore > 0f)
            .OrderByDescending(x => x.Result.FinalScore)
            .ToList();

        // threshold + minResults: first filter by threshold, then ensure minimum results
        var thresholdFiltered = allScored.Where(x => x.Result.FinalScore >= _options.Threshold).ToList();
        var minResults = _options.MinResults;

        var finalResults = thresholdFiltered.Count >= minResults
            ? thresholdFiltered
            : allScored.Take(Math.Max(minResults, thresholdFiltered.Count)).ToList();

        // Apply user limit (or default)
        var effectiveLimit = limit ?? _options.DefaultLimit;
        finalResults = finalResults.Take(effectiveLimit).ToList();

        var dtos = finalResults.Select(x =>
        {
            var dto = _mapper.MapToRecommendation(x.Result, eventsById[x.Result.EventVector.EventId]);
            dto.IsUpcoming = x.IsUpcoming;
            return dto;
        }).ToList();

        _logger.LogInformation(
            "Recommendations for user {UserId}: {Candidates} candidates, {ThresholdFiltered} above threshold, {Returned} returned, alpha {Alpha:F2}, {Ms} ms",
            userId, allScored.Count, thresholdFiltered.Count, dtos.Count, profile.Alpha, stopwatch.ElapsedMilliseconds);

        return new RecommendationResponse
        {
            Personalization = profile.Alpha,
            Events = dtos
        };
    }

    private async Task<List<ScoredEventResult>> ScoreGroupAsync(
        UserProfileVector profile,
        List<Event> events,
        bool isUpcoming,
        CancellationToken ct)
    {
        if (events.Count == 0) return [];

        var vectors = await _representer.BuildEventVectorListAsync(events, ct);
        var scored = await _engine.ScoreEventsAsync(profile, vectors, isUpcoming, ct);

        return scored;
    }
}
