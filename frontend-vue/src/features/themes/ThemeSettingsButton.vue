<script setup lang="ts">
import { ref } from 'vue'
import { OiPalette } from '@openvue/openicons-vue'
import Button from 'openvue/button'
import Popover from 'openvue/popover'
import ToggleSwitch from 'openvue/toggleswitch'
import { isDark, toggleDarkMode } from '@/composables/theme'
import ThemeSwitcher from './ThemeSwitcher.vue'

const popover = ref<InstanceType<typeof Popover> | null>(null)
const isOpen = ref(false)
</script>

<template>
  <Button
    type="button"
    severity="contrast"
    class="p-1"
    aria-label="Appearance settings"
    aria-haspopup="dialog"
    aria-controls="theme-settings-panel"
    :aria-expanded="isOpen"
    title="Appearance"
    @click="popover?.toggle($event)"
  >
    <OiPalette size="1.5rem" aria-hidden="true" />
  </Button>

  <Popover
    id="theme-settings-panel"
    ref="popover"
    aria-label="Appearance settings"
    @show="isOpen = true"
    @hide="isOpen = false"
  >
    <div class="flex flex-col gap-4 w-56 max-w-[calc(100vw-4rem)]">
      <div class="flex flex-col gap-3">
        <span class="font-medium">Theme color</span>
        <div class="flex flex-wrap gap-3 p-1">
          <ThemeSwitcher />
        </div>
      </div>

      <div class="flex items-center justify-between gap-4 border-t border-surface pt-4">
        <label for="header-dark-mode" class="cursor-pointer">Dark mode</label>
        <ToggleSwitch
          input-id="header-dark-mode"
          :model-value="isDark"
          @update:model-value="toggleDarkMode()"
        />
      </div>
    </div>
  </Popover>
</template>
