<script setup lang="ts">
import { ref } from 'vue'
import { useRouter, RouterLink } from 'vue-router'
import { useRegisterService } from '@/features/auth/services/useRegisterService'
import AuthPageWrapper from '@/features/auth/components/AuthPageWrapper.vue'
import RegisterForm from '../components/RegisterForm.vue'

const router = useRouter()

const { registerUser, isRegisterPending, registerError } = useRegisterService()
const errorMessage = ref('')

const handleGoogleLogin = () => {
  window.location.href = '/api/auth/google/login/redirect'
}

const onSubmit = async (values: unknown) => {
  errorMessage.value = ''
  const result = await registerUser(values)
  if (result?.success && result.email) {
    await router.push({
      path: '/confirm-email-sent',
      query: { email: btoa(result.email) }
    })
  } else if (result?.error) {
    errorMessage.value = result.error
  }
}
</script>

<template>
  <AuthPageWrapper>
    <template #title>Register</template>

    <template #body>
      <RegisterForm
        @submit="onSubmit"
        :loading="isRegisterPending"
      />

      <div v-if="errorMessage" class="text-red-500 text-sm mt-2">
        {{ errorMessage }}
      </div>

      <div class="relative mb-4">
        <div class="absolute inset-0 flex items-center">
          <div class="w-full border-t border-surface"></div>
        </div>
        <div class="relative flex justify-center text-sm">
          <span class="px-2 bg-white dark:bg-surface-900 text-muted-color">Or</span>
        </div>
      </div>

      <button
        @click="handleGoogleLogin"
        class="flex items-center justify-center gap-2 w-full px-4 py-2 rounded-border border-2 border-surface bg-white dark:bg-surface-800 hover:bg-surface-100 dark:hover:bg-surface-700 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
        type="button"
      >
        <img src="@/assets/google/google_icon.svg" alt="Google" class="w-5 h-5" />
        <span class="font-medium">Continue with Google</span>
      </button>

      <div class="text-center text-sm mt-4">
        Already have an account?
        <RouterLink to="/login" class="font-semibold text-primary hover:underline ml-1">
          Log in
        </RouterLink>
      </div>
    </template>
  </AuthPageWrapper>
</template>
