using GameNewsHub.Contracts.Events;
using GameNewsHub.Data.Entities;
using Riok.Mapperly.Abstractions;
using System.Linq;

namespace GameNewsHub.Api.Features.Events;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class EventMapper
{
    [MapPropertyFromSource(nameof(EventDetailDto.RelatedEvents), Use = nameof(MapRelatedEvents))]
    public static partial EventDetailDto ToDetailDto(Event source);
    public static partial IQueryable<EventDetailDto> ProjectToDetailDto(this IQueryable<Event> query);

    private static List<EventListNameDto> MapRelatedEvents(Event source) =>
        source.Series.Events
            .Where(related => related.Id != source.Id)
            .Select(related => ToListNameDto(related))
            .ToList();

    public static partial EventListItemDto ToListItemDto(Event source);
    public static partial EventListNameDto ToListNameDto(Event source);
    public static partial IQueryable<EventListItemDto> ProjectToListItemDto(this IQueryable<Event> query);
}