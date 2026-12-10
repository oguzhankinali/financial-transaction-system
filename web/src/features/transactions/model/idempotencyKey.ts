import { ApiError } from '@/shared/api/ApiError'

// One key per attempt: it survives retries and is replaced once the server has recorded a result.
export function createIdempotencyKey() {
  let key: string | null = null

  return {
    current: () => (key ??= crypto.randomUUID()),
    reset: () => {
      key = null
    },
  }
}

// 422 is a recorded (failed) transaction; after anything else the same request may be sent again.
export const isRecordedFailure = (error: unknown) => error instanceof ApiError && error.status === 422

export const canRetrySameRequest = (error: unknown) =>
  error instanceof ApiError &&
  (error.status === 0 || error.status >= 500 || error.code === 'ConcurrencyConflict')
