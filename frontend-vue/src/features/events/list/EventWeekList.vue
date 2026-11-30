<script setup lang="ts">
import type { EventListItemDto } from '@/api/generated/models';
import { addDays, monthDayFormatter } from '@/utils/date';
import { OiBan, OiTimes } from '@openvue/openicons-vue';
import { computed, ref } from 'vue';
import { useGetEvents } from '@/api/generated/index.ts';
import EventFullDateItem from './EventFullDateItem.vue';

const query = ref({
  from: new Date().toISOString(),
  to: addDays(new Date(), 15).toISOString()
});

const { data: responseData, isPending } = useGetEvents(query);

const eventsData = computed(() => {
  return Array.isArray(responseData.value) 
    ? responseData.value 
    : responseData.value?.data ?? [];
});

const events = computed(() => {
  if (!eventsData.value || eventsData.value.length === 0) return [];
  return [...eventsData.value].sort((a, b) => 
    new Date(a.startTime!).getTime() - new Date(b.startTime!).getTime()
  );
});

</script>

<template>
  <Panel class="flex flex-col" :pt="{ content: { class: '!p-0' }, header: { class: '!pb-0' } }">
    <template #header>
      <h3 class="text-xl flex-1 shrink-0">Upcoming this week</h3>
    </template>
    <div class="flex flex-col items-center">
      <Divider class="max-w-[90%]" />
      <div class="flex flex-col items-center gap-5">
        <!-- 1. Ładowanie -->
        <template v-if="isPending">
          <Skeleton class="h-12 w-full my-2" />
        </template>
        
        <!-- 2. Są wydarzenia -->
        <template v-else-if="events.length > 0">
          <EventFullDateItem v-for="e in events" :key="e.id" :event="e" />
        </template>
        
        <!-- 3. Brak wydarzeń -->
        <div v-if="isPending || events?.length == 0">
          <span class="text-muted-color">No recommended events.</span>
        </div>
      </div>
    </div>
    <RouterLink to="/events" class="flex justify-center p-2">
      <Button variant="outlined">View calendar</Button>
    </RouterLink>
  </Panel>
</template>