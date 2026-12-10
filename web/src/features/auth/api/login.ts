import { apiRequest } from '@/shared/api/client'
import type { LoginInput, LoginResult } from '@/shared/api/types'

export const login = (input: LoginInput) =>
  apiRequest<LoginResult>('/api/auth/login', { method: 'POST', body: input })
