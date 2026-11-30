<script setup lang="ts">
import type { EventListItemDto, RecommendationDto } from '@/api/generated/models';
import { formatEventDate, formatTime } from '@/utils/date';
import { useRouter } from 'vue-router';
import { OiInfo } from '@openvue/openicons-vue';
import { Badge, Button } from 'openvue';
import { ref, computed, watch } from 'vue';
import RecommendationDetailsDialog from '@/features/events/calendar/RecommendationDetailsDialog.vue';

const router = useRouter()

const props = defineProps<{
  event: EventListItemDto | RecommendationDto
}>()

const dialogVisible = ref(false)

const score = computed(() => 'score' in props.event ? (props.event as RecommendationDto).score : undefined)

function goToEvent() {
  router.push({ name: 'event-detail', params: { id: props.event.id } })
}

watch(() => props.event.id, () => {
  dialogVisible.value = false
})
</script>

<template>
  <div class="px-2 py-1 mx-2 my-3 cursor-pointer hover:bg-highlight transition-colors duration-100 ease-in-out rounded-md" 
    @click="goToEvent" 
  >
    <div class="flex items-start justify-between gap-2">
      <span class="text-sm font-medium block break-words">{{ props.event.name }}</span>
      <Button variant="text" size="small" class="p-0 m-0 shrink-0" @click.stop="dialogVisible = true" v-if="score?.details">
        <OiInfo size="1rem" />
      </Button>
    </div>
    <p class="text-sm text-muted-color">
      {{ formatEventDate(props.event.startTime) }}
      <template v-if="props.event.endTime"> 
        – {{ formatEventDate(props.event.endTime) }}
      </template>
    </p>

    <!-- Labels + details button -->
    <div v-if="score?.labels?.length || score?.details" class="flex items-center justify-between gap-2 mt-1">
      <div class="flex flex-wrap gap-1">
        <Badge v-for="(label, idx) in score.labels" :key="idx" :value="((label.text ?? (label as any).Text ?? '') as string) + (label.count ? ' ×' + label.count : '')" severity="contrast" class="text-[10px] px-1.5 py-0.5" />
      </div>
      <Button v-if="score?.details" variant="text" size="small" class="p-0 m-0 shrink-0" @click.stop="dialogVisible = true">
        Show details
      </Button>
    </div>

    <RecommendationDetailsDialog 
      v-model:visible="dialogVisible" 
      :event="props.event as RecommendationDto" 
    />
  </div>
</template>
