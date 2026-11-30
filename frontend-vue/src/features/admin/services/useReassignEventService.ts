import { getGetAdminSeriesSearchInfiniteQueryKey, useGetAdminSeriesSearchInfinite, useGetEventsSearchInfinite, usePatchAdminEventsIdSeries } from '@/api/generated'
import { keepPreviousData, useQueryClient } from '@tanstack/vue-query'
import { computed, ref } from 'vue'
import { useConfirm, useToast } from 'openvue'

const EVENT_PAGE_SIZE = 20;
const SERIES_PAGE_SIZE = 12;

export function useReassignEventService() {
  const eventQuery = ref('')
  const seriesQuery = ref('')

  const queryClient = useQueryClient()
  const confirm = useConfirm()
  const toast = useToast()

  const selectedEventId = ref<string | number | undefined>(undefined)
  const selectedSeriesId = ref<string | number | undefined>(undefined)

  const {
    data: eventPages,
    fetchNextPage: fetchMoreEvents,
    hasNextPage: hasMoreEvents,
    isFetchingNextPage: loadingMoreEvents
  } = useGetEventsSearchInfinite(
    computed(() => ({ query: eventQuery.value, pageSize: EVENT_PAGE_SIZE })),
    {
      query: {
        initialPageParam: 1,
        getNextPageParam: (lastPage, allPages) => {
          const total = Number(lastPage.total)
          return allPages.length * EVENT_PAGE_SIZE < total ? allPages.length + 1 : undefined
        },
        placeholderData: keepPreviousData
      }
    }
  )

  const events = computed(() => eventPages.value?.pages.flatMap(p => p.items) ?? [])

  const {
    data: seriesPages,
    fetchNextPage: fetchMoreSeries,
    hasNextPage: hasMoreSeries,
    isFetchingNextPage: loadingMoreSeries
  } = useGetAdminSeriesSearchInfinite(
    computed(() => ({ query: seriesQuery.value, pageSize: SERIES_PAGE_SIZE })),
    {
      query: {
        initialPageParam: 1,
        getNextPageParam: (lastPage, allPages) => {
          const total = Number(lastPage.total)
          return allPages.length * SERIES_PAGE_SIZE < total ? allPages.length + 1 : undefined
        },
        placeholderData: keepPreviousData
      }
    }
  )

  const series = computed(() => seriesPages.value?.pages.flatMap(p => p.items) ?? [])

  const { mutate: reassignEventToSeries } = usePatchAdminEventsIdSeries()

  function onSelectEvent(id: number | string) {
    selectedEventId.value = id
  }

  function onSelectSeries(id: number | string) {
    selectedSeriesId.value = id
  }

  function reassignSeries() {
    if (!selectedEventId.value || !selectedSeriesId.value) return;

    const targetEvent = events.value.find((e) => e?.id == selectedEventId.value)
    const newSeries = series.value.find((s) => s?.id == selectedSeriesId.value)
    const currentSeries = series.value.find((s) =>
      s?.events?.some((e) => e.id == selectedEventId.value))

    const eventName = targetEvent?.name ?? `Event #${selectedEventId.value}`
    const newSeriesName = newSeries?.displayName ?? `Series #${selectedSeriesId.value}`
    const currentSeriesName = currentSeries?.displayName ?? `No series`

    confirm.require({
      header: 'Confirm Reassignment',
      message: `Reassigning "${eventName}" from "${currentSeriesName}" to "${newSeriesName}". Are you sure?`,
      rejectProps: {
        label: 'Cancel',
        severity: 'secondary',
        outlined: true
      },
      acceptProps: {
        label: 'Reassign',
        severity: 'primary'
      },
      accept: () => {
        reassignEventToSeries(
          {
            id: Number(targetEvent?.id),
            params: {
              seriesId: newSeries?.id
            }
          },
          {
            onSuccess: () => {
              toast.add({ severity: 'success', summary: 'Event reassigned', life: 3000 })
              queryClient.invalidateQueries({
                queryKey: getGetAdminSeriesSearchInfiniteQueryKey()
              })

              selectedEventId.value = undefined
              selectedSeriesId.value = undefined
            },
            onError: () => {
              toast.add({ severity: 'error', summary: 'Reassignment failed', life: 3000 })
            }
          }
        )
      }
    })
  }

  return {
    eventQuery,
    seriesQuery,
    selectedEventId,
    selectedSeriesId,
    events,
    series,
    hasMoreEvents,
    loadingMoreEvents,
    hasMoreSeries,
    loadingMoreSeries,
    fetchMoreEvents,
    fetchMoreSeries,
    onSelectEvent,
    onSelectSeries,
    reassignSeries
  }
}
