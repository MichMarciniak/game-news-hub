<script setup lang="ts">
defineOptions({ name: 'ProfileSettings' })
</script>

<template>
  <div class="flex flex-col gap-1 my-4">
    <!-- Disabled until the backend recommendation service uses this setting.
    <div
      v-for="setting in settingsConf" 
      :key="setting.key"
      class="flex gap-1 items-center" 
    >
      <ToggleSwitch 
        :inputId="setting.key"   
        :model-value="user?.settings?.[setting.key] ?? false"
        @update:model-value="val => updateSetting(setting.key, val)"
      />
      <label :for="setting.key">{{ setting.label }}</label>
    </div>
    -->
  </div>
</template>
