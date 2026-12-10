import { useSyncExternalStore } from 'react'
import { getSession, subscribeSession } from './sessionStore'

export function useSession() {
  return useSyncExternalStore(subscribeSession, getSession)
}

// Only hides what the user cannot do; the API is what actually enforces the role.
export function useCanWrite() {
  return useSession()?.role === 'Operator'
}
