<script setup lang="ts">
import { useReassignEventService } from '@/features/admin/services/useReassignEventService'
import DebouncedInput from '../shared/DebouncedInput.vue'

const {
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
} = useReassignEventService()
</script>

<template>
  <div class="relative flex flex-col items-center w-full -m-3">
    <Splitter class="flex h-full shrink-0 w-full max-h-[calc(100vh-5rem)]">
      <SplitterPanel class="overflow-hidden flex flex-col min-h-0 p-2" :min-size="20">
        <DebouncedInput
          placeholder="Search event..."
          v-model="eventQuery"
        />
        <div class="overflow-y-scroll h-full p-2">
          <ul class="flex flex-col gap-1">
            <li
              v-for="e in events" :key="e?.id"
              @click="onSelectEvent(Number(e?.id))"
              class="flex items-center p-2 rounded-md cursor-pointer transition-colors "
              :class="[selectedEventId == e?.id ? 'bg-primary text-primary-contrast font-medium' : 'hover:bg-highlight']"
            >
              <span>{{ e?.name }}</span>
            </li>
          </ul>
          <div class="flex flex-col items-center mt-4">
            <Button v-if="hasMoreEvents" label="Show more" :loading="loadingMoreEvents" @click="fetchMoreEvents()" variant="outlined"/>
          </div>
        </div>

      </SplitterPanel>
      <SplitterPanel class="overflow-hidden flex flex-col p-2">
        <DebouncedInput
          placeholder="Search series..."
          v-model="seriesQuery"
        />
        <div class="overflow-y-scroll h-full min-h-0">

          <Accordion multiple values="[]">
            <AccordionPanel v-for="s in series" :value="s?.id" :key="s?.id">
              <AccordionHeader :class="[selectedSeriesId == s?.id ? 'bg-primary text-primary-contrast font-medium' : 'hover:bg-highlight']"">
                {{ s?.displayName }} ({{ s?.events?.length }})
              </AccordionHeader>
              <AccordionContent class="p-2">
                <div class="cursor-pointer flex flex-col gap-1 pl-2 border-l-2 border-surface">
                  <div
                    v-for="e in s?.events" :key="e.id"
                    @click="onSelectSeries(Number(s?.id))"
                    class="group flex items-center justify-between p-2 rounded-md cursor-pointer transition-all duration-150 text-sm"
                    :class="[selectedSeriesId === s?.id
                      ? 'bg-highlight border-primary text-primary font-medium shadow-sm'
                      : 'border-transparent hover:bg-highlight'
                    ]"
                  >
                    <span>
                      {{ e.name }}
                    </span>
                  </div>
                </div>
              </AccordionContent>
            </AccordionPanel>
          </Accordion>
          <div class="flex flex-col items-center mt-4">
            <Button v-if="hasMoreSeries" label="Show more" :loading="loadingMoreSeries" @click="fetchMoreSeries()" variant="outlined"/>
          </div>
        </div>
      </SplitterPanel>
    </Splitter>
    <Button @click="reassignSeries" label="Reassign" :disabled="!selectedEventId && !selectedSeriesId"/>
  </div>

</template>
