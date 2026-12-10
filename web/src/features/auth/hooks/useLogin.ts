import { useMutation } from '@tanstack/react-query'
import { startSession } from '@/shared/session/sessionStore'
import { login } from '../api/login'

export function useLogin() {
  return useMutation({
    mutationFn: login,
    // Trimmed like the API does, so per-user records are found whatever was typed.
    onSuccess: (result, { userName }) => startSession({ ...result, userName: userName.trim() }),
  })
}
