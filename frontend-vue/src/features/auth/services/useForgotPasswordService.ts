import { usePostAuthForgotPassword } from '@/api/generated'
import { resetPasswordRequestSchema } from '@/features/auth/schemas'
import type { EmailDto } from '@/api/generated/models'
import { useToast } from 'openvue'

export function useForgotPasswordService() {
  const { mutate: sendForgotPassword, isPending: isForgotPending } = usePostAuthForgotPassword()
  const toast = useToast()

  const forgotPassword = (rawValues: EmailDto) => {
    const result = resetPasswordRequestSchema.safeParse(rawValues)
    if (!result.success) {
      toast.add({ severity: 'error', summary: 'Invalid email', detail: result.error.issues[0]?.message ?? 'Enter a valid email address', life: 3000 })
      return
    }

    sendForgotPassword(
      { data: result.data },
      {
        onSuccess: () => {
          toast.add({ severity: 'success', summary: 'Email sent', detail: 'If account exists, you will receive instructions', life: 3000 })
        },
        onError: () => {
          toast.add({ severity: 'error', summary: 'Email could not be sent', detail: 'Please try again later', life: 3000 })
        }
      }
    )
  }

  return { forgotPassword, isForgotPending }
}
