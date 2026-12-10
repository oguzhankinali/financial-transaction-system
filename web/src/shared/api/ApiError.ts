export const NETWORK_ERROR = 'NetworkError'

export interface FieldError {
  field: string
  code: string
  message: string
}

interface ApiErrorDetails {
  status: number
  code: string
  message: string
  fieldErrors?: FieldError[]
  transactionId?: number
  referenceNo?: string
  retryAfterSeconds?: number
}

export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly fieldErrors: FieldError[]
  readonly transactionId?: number
  readonly referenceNo?: string
  readonly retryAfterSeconds?: number

  constructor(details: ApiErrorDetails) {
    super(details.message)
    this.name = 'ApiError'
    this.status = details.status
    this.code = details.code
    this.fieldErrors = details.fieldErrors ?? []
    this.transactionId = details.transactionId
    this.referenceNo = details.referenceNo
    this.retryAfterSeconds = details.retryAfterSeconds
  }
}

// A 4xx answer will not change by asking again; a network or server failure may.
export const isTemporary = (error: unknown) =>
  error instanceof ApiError && (error.status === 0 || error.status >= 500)
