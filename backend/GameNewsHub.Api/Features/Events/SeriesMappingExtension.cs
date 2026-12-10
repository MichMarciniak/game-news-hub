using GameNewsHub.Contracts.Events;
using GameNewsHub.Data.Entities;
using Riok.Mapperly.Abstractions;

namespace GameNewsHub.Api.Features.Events;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class SeriesMapper
{
    public static partial SeriesDto ToDto(EventSeries source);

    [MapProperty(nameof(EventSeries.Events), nameof(AdminSeriesDto.DisplayName), Use = nameof(GetDisplayName))]
    public static partial AdminSeriesDto ToAdminDto(EventSeries source);
    public static partial IQueryable<AdminSeriesDto> ProjectToAdminDto(this IQueryable<EventSeries> query);

    private static string GetDisplayName(ICollection<Event> events) =>
        events.OrderByDescending(e => e.StartTime)
            .Select(e => e.NormalizedName)
            .FirstOrDefault() ?? string.Empty;
}