<script setup lang="ts">
import type { RecommendationDto } from '@/api/generated/models';
import { useFollowedEvents } from '@/composables/eventFollows';
import FollowHeart from '@/features/shared/FollowHeart.vue';
import { formatTime } from '@/utils/date';
import { OiArrowRight, OiClock, OiHeartFill, OiTimes } from '@openvue/openicons-vue';
import { Popover, Badge, Button } from 'openvue';
import { computed, ref } from 'vue';
import { useRouter } from 'vue-router';

const props = defineProps<{
  event: RecommendationDto | null
}>();

const emit = defineEmits<{
  (e: 'show-details'): void
}>();

const router = useRouter();

const popRef = ref<InstanceType<typeof Popover> | null>(null);
const activeEventId = ref<string | null>(null);

const { followedEventIds, toggleFollowEvent } = useFollowedEvents();
const isFollowed = computed(() => !!activeEventId.value && followedEventIds.value.has(String(activeEventId.value)));

function open(jsEvent: Event, target: HTMLElement, eventId: string) {
  const isOpenOnSameEvent = activeEventId.value === eventId;

  if (isOpenOnSameEvent) {
    hide();
    return;
  }

  popRef.value?.hide();
  activeEventId.value = eventId;
  popRef.value?.show(jsEvent, target);
}

function hide() {
  popRef.value?.hide();
  activeEventId.value = null;
}

defineExpose({ open, hide });

function goToEvent() {
  router.push({ name: 'event-detail', params: { id: activeEventId.value } });
}
</script>

<template>
  <Popover ref="popRef">
    <div v-if="props.event" class="flex flex-col gap-4 min-w-[320px] max-w-[400px]">
      <!-- Header -->
      <div class="flex justify-between gap-4">
        <span class="text-semibold! max-w-70 text-center">{{ props.event.name }}</span>
        <div class="flex items-center gap-2">
          <Badge :value="props.event.isUpcoming ? 'Upcoming' : 'Ended'" :severity="props.event.isUpcoming ? 'success' : 'secondary'" class="text-xs" />
          <Button class="p-0 m-0 hover:bg-transparent hover:text-muted-color text-color" variant="text" @click="hide">
            <OiTimes size="1.5rem" title="close" />
          </Button>
        </div>
      </div>

      <!-- Labels chips -->
      <div v-if="props.event.score?.labels?.length" class="flex flex-wrap gap-1.5">
        <Badge v-for="(label, idx) in props.event.score.labels" :key="idx" :value="((label.text ?? (label as any).Text ?? '') as string) + (label.count ? ' ×' + label.count : '')" severity="contrast" class="text-xs" />
      </div>

      <!-- Basic info -->
      <div class="text-muted-color flex justify-between gap-5 border-t pt-3">
        <div class="flex items-center gap-1">
          <OiClock size="1rem" />
          <div>
            <span>{{ formatTime(props.event?.startTime) }}</span>
            <span v-if="props.event?.endTime" class="text-muted-color"> - {{ formatTime(props.event?.endTime) }}</span>
          </div>
        </div>
        <div class="flex items-center gap-1">
          <OiHeartFill size="1rem" />
          <span>{{ props.event?.followerCount }}</span>
        </div>
      </div>

      <!-- Details button -->
      <div v-if="props.event.score?.details" class="border-t pt-3 flex justify-end">
        <Button variant="text" size="small" @click="emit('show-details')">
          Show details
        </Button>
      </div>

      <!-- Actions -->
      <div class="flex items-center justify-between border-t pt-3">
        <FollowHeart :is-followed="isFollowed" @click="toggleFollowEvent(activeEventId as string)" />
        <Button variant="text" class="p-0 m-0" @click="goToEvent" aria-label="go-to-event">
          <OiArrowRight size="1.5rem" />
        </Button>
      </div>
    </div>
  </Popover>
</template>