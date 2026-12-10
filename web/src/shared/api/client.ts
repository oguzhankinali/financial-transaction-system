import { endSession, getSession } from '@/shared/session/sessionStore'
import { ApiError, NETWORK_ERROR, type FieldError } from './ApiError'

const BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:8080'
const REQUEST_TIMEOUT_MS = 30_000

export type QueryParams = Record<string, string | number | undefined>

interface ProblemBody {
  title?: string
  code?: string
  errors?: FieldError[]
  transactionId?: number
  referenceNo?: string
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH'
  query?: QueryParams
  body?: unknown
  idempotencyKey?: string
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response: Response
  try {
    response = await send(path, options)
  } catch {
    throw unreachable()
  }

  const body: unknown = await response.json().catch(() => undefined)

  if (response.ok) {
    // A success whose body cannot be read leaves the outcome unknown.
    if (body === undefined) throw unreachable()
    return body as T
  }

  if (response.status === 401) {
    endSession()
  }

  throw toApiError(response, body)
}

const unreachable = () =>
  new ApiError({ status: 0, code: NETWORK_ERROR, message: 'Sunucuya ulaşılamadı.' })

function send(path: string, { method = 'GET', query, body, idempotencyKey }: RequestOptions) {
  const headers = new Headers({ 'Accept-Language': 'tr' })
  const token = getSession()?.accessToken
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (body !== undefined) headers.set('Content-Type', 'application/json')
  if (idempotencyKey) headers.set('Idempotency-Key', idempotencyKey)

  return fetch(buildUrl(path, query), {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
  })
}

function buildUrl(path: string, query: QueryParams = {}) {
  const url = new URL(path, BASE_URL)
  for (const [name, value] of Object.entries(query)) {
    if (value !== undefined && value !== '') url.searchParams.set(name, String(value))
  }
  return url
}

function toApiError(response: Response, body: unknown) {
  const problem = (body ?? {}) as ProblemBody
  const retryAfter = response.headers.get('Retry-After')

  return new ApiError({
    status: response.status,
    code: problem.code ?? 'Unexpected',
    message: problem.title ?? `İstek başarısız oldu (HTTP ${response.status}).`,
    fieldErrors: problem.errors,
    transactionId: problem.transactionId,
    referenceNo: problem.referenceNo,
    retryAfterSeconds: retryAfter ? Number(retryAfter) : undefined,
  })
}
