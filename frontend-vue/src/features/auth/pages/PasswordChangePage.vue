<script setup lang="ts">
import { ref, computed } from 'vue'
import { useChangePasswordService } from '@/features/auth/services/useChangePasswordService'
import { useAuthStore } from '@/stores/auth'
import { storeToRefs } from 'pinia'
import Password from 'openvue/password'
import PasswordWithHints from '@/features/auth/PasswordWithHints.vue'
import Button from 'openvue/button'
import FloatLabel from 'openvue/floatlabel'

const visible = ref(false)
const oldPassword = ref('')
const newPassword = ref('')
const confirmPassword = ref('')

const { changeUserPassword, changePasswordError } = useChangePasswordService()

const handleSubmit = async () => {
  await changeUserPassword({
    oldPassword: oldPassword.value,
    newPassword: newPassword.value,
    confirmPassword: confirmPassword.value
  })
  visible.value = false
}
</script>

<template>
  <div>
    <Drawer v-model:visible="visible" position="full" header="Change password">
      <form
        @submit.prevent="handleSubmit"
        class="mx-auto mt-[5rem] max-w-md flex flex-col gap-5"
      >
        <FloatLabel variant="on">
          <Password
            name="oldPassword"
            inputId="oldPassword"
            toggleMask
            fluid
            variant="filled"
            :feedback="false"
            v-model="oldPassword"
          />
          <label for="oldPassword">Current password</label>
        </FloatLabel>

        <FloatLabel variant="on">
          <PasswordWithHints
            name="newPassword"
            v-model="newPassword"
          />
          <label for="newPassword">New password</label>
        </FloatLabel>

        <FloatLabel variant="on">
          <PasswordWithHints
            name="confirmPassword"
            v-model="confirmPassword"
            :show-hints="false"
          />
          <label for="confirmPassword">Confirm new password</label>
        </FloatLabel>

        <div v-if="changePasswordError" class="text-red-500 text-sm">
          {{ changePasswordError }}
        </div>
        <div class="flex justify-between">
          <Button type="button" label="Cancel" variant="outlined" @click="visible = false" />
          <Button type="submit" label="Change" severity="primary" />
        </div>
      </form>
    </Drawer>
    <Button label="Change password" severity="primary" @click="visible = true" />
  </div>
</template>
