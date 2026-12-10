import { useMutation } from '@tanstack/react-query'
import { startSession } from '@/shared/session/sessionStore'
import { login } from '../api/login'

export function useLogin() {
  return useMutation({
    mutationFn: login,
    onSuccess: (result, { userName }) => startSession({ ...result, userName }),
  })
}
