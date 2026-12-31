<script setup lang="ts">
withDefaults(defineProps<{
  modelValue?: string
  name: string
  placeholder?: string
  showHints?: boolean
}>(), {
  placeholder: undefined,
  modelValue: '',
  showHints: true
})

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void
}>()
</script>

<template>
  <Password
    :name="name"
    :inputId="name"
    :placeholder="placeholder"
    toggleMask
    fluid
    variant="filled"
    :feedback="showHints"
    :model-value="modelValue"
    @update:model-value="emit('update:modelValue', $event)"
  >
    <template #header v-if="showHints">
      <div class="font-semibold text-xs mb-2">Strength</div>
    </template>

    <template #footer v-if="showHints">
      <div class="mt-2 pt-2 border-t">
        <p class="text-xs font-semibold mb-1">Password requirements:</p>
        <ul class="text-xs list-disc pl-4 space-y-1">
          <li>Minimum 15 characters</li>
          <li>Use a unique password or a long passphrase</li>
          <li>Avoid common passwords and predictable patterns</li>
        </ul>
      </div>
    </template>
  </Password>
</template>
