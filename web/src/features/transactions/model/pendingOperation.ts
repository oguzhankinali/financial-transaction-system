import { ApiError } from '@/shared/api/ApiError'
import type { MoneyCommand } from './moneyForm'

// A money request whose result is not known yet. It is kept per user in sessionStorage, so a reload
// or a visit to another page does not lose its Idempotency-Key.
export interface PendingOperation {
  userName: string
  idempotencyKey: string
  command: MoneyCommand
}

const listeners = new Set<() => void>()
const storageKey = (userName: string) => `fts.pendingOperation.${userName}`

export function subscribePending(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

// Returns the stored text: it stays equal between renders, which useSyncExternalStore needs.
export const readPending = (userName: string) => sessionStorage.getItem(storageKey(userName))

export function savePending(operation: PendingOperation) {
  sessionStorage.setItem(storageKey(operation.userName), JSON.stringify(operation))
  listeners.forEach((listener) => listener())
}

// With a key, only that request's record is removed: a late answer must not delete a newer one.
export function clearPending(userName: string, idempotencyKey?: string) {
  const stored = readPending(userName)
  if (idempotencyKey && stored && (JSON.parse(stored) as PendingOperation).idempotencyKey !== idempotencyKey) return

  sessionStorage.removeItem(storageKey(userName))
  listeners.forEach((listener) => listener())
}

// 401 and 429 say nothing about an earlier attempt with the same key, so the record is kept for them too.
export const mayHaveBeenApplied = (error: unknown) =>
  !(error instanceof ApiError) ||
  error.status === 0 ||
  error.status >= 500 ||
  error.status === 401 ||
  error.status === 429 ||
  error.code === 'ConcurrencyConflict'
