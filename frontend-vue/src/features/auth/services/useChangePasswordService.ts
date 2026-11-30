import { usePostAuthChangePassword } from '@/api/generated'
import { changePasswordSchema } from '@/features/auth/schemas'
import type { ChangePasswordDto, ProblemDetails } from '@/api/generated/models'
import { useToast } from 'openvue'
import { ref } from 'vue'
import { AxiosError } from 'axios'

export function useChangePasswordService() {
  const { mutate: changePassword, isError: isChangeError } = usePostAuthChangePassword()
  const changePasswordError = ref<string | null>(null)
  const toast = useToast()

  const changeUserPassword = async (rawValues: unknown): Promise<void> => {
    return new Promise((resolve, reject) => {
      changePasswordError.value = null
      const values = changePasswordSchema.parse(rawValues) as ChangePasswordDto & { confirmPassword?: string }

      // confirmPassword is a frontend-only validation field, not sent to backend
      const { confirmPassword, ...dto } = values

      changePassword({ data: dto }, {
        onSuccess: () => {
          toast.add({ severity: 'success', summary: 'Password changed' })
          resolve()
        },
        onError: (error: unknown) => {
          const err = error as AxiosError<ProblemDetails>
          changePasswordError.value = err.response?.data?.title || 'Password change error'
          reject(error)
        }
      })
    })
  }

  return { changeUserPassword, changePasswordError, isChangeError }
}
