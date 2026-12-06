using GameNewsHub.Data.Entities;
using GameNewsHub.External.Igdb.Dtos;

namespace GameNewsHub.Sync.Core.Events;

public static class EventChangeDetector
{
    public static bool HasBasicChanges(IgdbDiscoverEventDto dto, Event existing)
    {
        return dto.Name != existing.Name
            || DateTimeOffset.FromUnixTimeSeconds(dto.StartTime) != existing.StartTime
            || NormalizeEndTime(dto) != existing.EndTime
            || Normalize(dto.Description) != Normalize(existing.Description)
            || Normalize(dto.LiveStreamUrl) != Normalize(existing.LiveStreamUrl);
    }

    public static bool HasGameChanges(IgdbDiscoverEventDto dto, Event existing)
    {
        var incoming = (dto.Games?.Select(g => g.IgdbId).OrderBy(id => id).ToList() ?? new List<int>());
        var current = (existing.Games?.Select(g => g.IgdbId).OrderBy(id => id).ToList() ?? new List<int>());
        return !incoming.SequenceEqual(current);
    }

    public static bool HasChanges(IgdbDiscoverEventDto dto, Event existing)
    {
        return HasBasicChanges(dto, existing) || HasGameChanges(dto, existing);
    }

    private static DateTimeOffset? NormalizeEndTime(IgdbDiscoverEventDto dto)
    {
        return dto.EndTime.HasValue ? DateTimeOffset.FromUnixTimeSeconds(dto.EndTime.Value) : null;
    }

    private static string Normalize(string? value) => value ?? string.Empty;
}
