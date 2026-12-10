import { QueryClient } from '@tanstack/react-query'
import { isTemporary } from '@/shared/api/ApiError'
import { getSession, subscribeSession } from '@/shared/session/sessionStore'

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: (failureCount, error) => failureCount < 1 && isTemporary(error) },
    // "always" stops an offline write from being queued and sent later without the user knowing.
    mutations: { networkMode: 'always' },
  },
})

subscribeSession(() => {
  if (!getSession()) queryClient.clear()
})
