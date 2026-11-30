<script setup lang="ts">
import { Form, type FormSubmitEvent } from '@openvue/forms'
import InputText from 'openvue/inputtext'
import PasswordWithHints from '@/features/auth/PasswordWithHints.vue'
import Message from 'openvue/message'
import Button from 'openvue/button'
import { registerResolver } from '@/features/auth/schemas'

const props = withDefaults(defineProps<{
  initialValues?: Record<string, unknown>
  loading?: boolean
}>(), {
  initialValues: () => ({ username: '', email: '', password: '', confirmPassword: '' }),
  loading: false
})

const emit = defineEmits<{
  (e: 'submit', values: unknown): void
}>()

const resolver = registerResolver

const onSubmit = ({ valid, values }: FormSubmitEvent) => {
  if (!valid) return
  emit('submit', values)
}
</script>

<template>
  <Form
    :initial-values="initialValues"
    :resolver="resolver"
    @submit="onSubmit"
    v-slot="$form"
    class="flex flex-col gap-4"
  >
    <div class="flex flex-col gap-1">
      <FloatLabel variant="on">
        <InputText name="username" id="username" type="text" placeholder="twojanazwa" fluid />
        <label for="username">Username</label>
      </FloatLabel>
      <Message v-if="$form.username?.invalid" severity="error" size="small" variant="simple">
        {{ $form.username.error?.message }}
      </Message>
    </div>

    <div class="flex flex-col gap-1">
      <FloatLabel variant="on">
        <InputText name="email" id="email" type="text" placeholder="twoj@email.com" fluid />
        <label for="email">Email</label>
      </FloatLabel>
      <Message v-if="$form.email?.invalid" severity="error" size="small" variant="simple">
        {{ $form.email.error?.message }}
      </Message>
    </div>

    <div class="flex flex-col gap-1">
      <FloatLabel variant="on">
        <PasswordWithHints
          name="password"
          :model-value="$form.password?.value ?? ''"
          @update:model-value="val => $form.password!.value = val"
        />
        <label for="password">Password</label>
      </FloatLabel>
      <Message v-if="$form.password?.invalid" severity="error" size="small" variant="simple">
        {{ $form.password.error?.message }}
      </Message>
    </div>

    <div class="flex flex-col gap-1">
      <FloatLabel variant="on">
        <PasswordWithHints
          name="confirmPassword"
          :model-value="$form.confirmPassword?.value ?? ''"
          @update:model-value="val => $form.confirmPassword!.value = val"
          :show-hints="false"
        />
        <label for="confirmPassword">Confirm password</label>
      </FloatLabel>
      <Message v-if="$form.confirmPassword?.invalid" severity="error" size="small" variant="simple">
        {{ $form.confirmPassword.error?.message }}
      </Message>
    </div>

    <Button type="submit" label="Register" severity="primary" class="mt-2" fluid :disabled="loading" />
  </Form>
</template>
