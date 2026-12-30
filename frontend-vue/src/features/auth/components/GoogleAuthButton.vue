<script setup lang="ts">
import { useRoute } from 'vue-router'
import { useAuthRedirect } from '@/composables/useAuthRedirect'

const route = useRoute()
const { saveRedirectPath } = useAuthRedirect()

const handleGoogleLogin = () => {
  const redirectPath = route.query.redirectPath
  saveRedirectPath(typeof redirectPath === 'string' ? redirectPath : undefined)
  window.location.href = '/api/auth/google/login/redirect'
}
</script>

<template>
  <button
    type="button"
    class="flex items-center justify-center gap-2 w-full px-4 py-2 rounded-border border-2 border-surface-300 bg-white text-surface-900 hover:bg-surface-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
    @click="handleGoogleLogin"
  >
    <img src="@/assets/google/google_icon.svg" alt="" class="w-5 h-5" />
    <span class="font-medium">Continue with Google</span>
  </button>
</template>
