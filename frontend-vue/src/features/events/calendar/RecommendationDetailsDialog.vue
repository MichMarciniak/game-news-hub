<script setup lang="ts">
import type { RecommendationDto } from '@/api/generated/models';
import { OiChartBar, OiTimes } from '@openvue/openicons-vue';
import { Dialog, Badge, ProgressBar, Button } from 'openvue';
import { computed } from 'vue';

const props = defineProps<{
  visible: boolean
  event: RecommendationDto
}>()

const emit = defineEmits<{
  (e: 'update:visible', val: boolean): void
}>()

const score = computed(() => props.event.score)

function getScoreColor(value: number | string | undefined): string {
  const num = typeof value === 'string' ? Number.parseFloat(value) : (value ?? 0)
  if (num >= 0.8) return 'green'
  if (num >= 0.5) return 'yellow'
  if (num >= 0.2) return 'orange'
  return 'red'
}

function getDetailLabel(key: string): string {
  const labels: Record<string, string> = {
    personalScore: 'Personal match',
    gameFacetContribution: 'Game relevance',
    genreFacetContribution: 'Genre match',
    platformGroupFacetContribution: 'Platform match',
    seriesFacetContribution: 'Series match',
  }
  return labels[key] || key
}

function percent(value: number | string | undefined): number {
  return Math.round((Number(value ?? 0)) * 100)
}
</script>

<template>
  <Dialog :visible="props.visible" :closable="false" :breakpoints="{'960px': '75vw','640px': '90vw'}" @update:visible="emit('update:visible', $event)">
    <template #header>
      <div class="flex items-center justify-between w-full">
        <span class="text-lg font-semibold">Why this recommendation?</span>
        <Button class="p-0 m-0 hover:bg-transparent hover:text-muted-color text-color" variant="text" @click="emit('update:visible', false)" aria-label="close">
          <OiTimes size="1.5rem" title="close" />
        </Button>
      </div>
    </template>

    <div class="flex flex-col gap-4">
      <!-- Match score -->
      <div v-if="score?.details?.personalScore != null" class="flex items-center gap-3">
        <div class="flex items-center gap-2">
          <OiChartBar size="1.25rem" class="text-primary" />
          <span class="text-sm font-medium">Match:</span>
          <Badge :value="percent(score.details.personalScore)" :severity="getScoreColor(score.details.personalScore)" class="px-2 py-0.5" />
        </div>
      </div>

      <!-- Labels -->
      <div v-if="score?.labels?.length" class="flex flex-wrap gap-1.5">
        <Badge v-for="(label, idx) in score.labels" :key="idx" :value="((label.text ?? (label as any).Text ?? '') as string) + (label.count ? ' ×' + label.count : '')" severity="contrast" class="text-xs" />
      </div>

      <!-- Details breakdown -->
      <div v-if="score?.details" class="space-y-3 text-sm">
        <div v-for="(val, key, idx) in score.details" :key="key ?? idx" class="flex flex-col gap-1">
          <div class="flex justify-between text-muted-color">
            <span>{{ getDetailLabel(key ?? '') }}</span>
            <span class="font-medium">{{ percent(val) }}%</span>
          </div>
          <ProgressBar :value="percent(val)" :showValue="false" class="h-1.5" />
        </div>
      </div>
    </div>

    <template #footer>
      <Button label="Close" outlined @click="emit('update:visible', false)" />
    </template>
  </Dialog>
</template>
