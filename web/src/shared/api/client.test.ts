import { describe, expect, it, vi } from 'vitest'
import { jsonResponse } from '@/test/jsonResponse'
import { apiRequest } from './client'
import { errorMessage } from './errorMessage'

const failWith = (response: () => Promise<Response>) => {
  vi.stubGlobal('fetch', vi.fn(response))
  return apiRequest('/api/customers').catch((error: unknown) => error)
}

describe('API errors', () => {
  it('shows the localized title and keeps the code and field errors', async () => {
    const error = await failWith(async () =>
      jsonResponse(400, {
        title: 'Doğrulama hatası.',
        code: 'ValidationFailed',
        errors: [{ field: 'email', code: 'InvalidEmail', message: 'Geçerli değil.' }],
      }),
    )

    expect(errorMessage(error)).toBe('Doğrulama hatası.')
    expect(error).toMatchObject({ status: 400, code: 'ValidationFailed', fieldErrors: [{ field: 'email' }] })
  })

  it('tells how long to wait when rate limited', async () => {
    const error = await failWith(
      async () =>
        new Response(JSON.stringify({ title: 'Çok fazla istek.' }), {
          status: 429,
          headers: { 'Retry-After': '30' },
        }),
    )

    expect(errorMessage(error)).toBe('Çok fazla istek. (30 saniye sonra)')
  })

  it('keeps the status of an error that is not JSON, such as a proxy page', async () => {
    const error = await failWith(async () => new Response('<html>Bad Gateway</html>', { status: 502 }))

    expect(error).toMatchObject({ status: 502 })
    expect(errorMessage(error)).toBe('İstek başarısız oldu (HTTP 502).')
  })

  it('treats a success with an unreadable body as an unknown outcome', async () => {
    const error = await failWith(async () => new Response('{"id":', { status: 201 }))

    expect(error).toMatchObject({ status: 0, code: 'NetworkError' })
  })

  it('reports an unreachable server', async () => {
    const error = await failWith(async () => {
      throw new TypeError('Failed to fetch')
    })

    expect(errorMessage(error)).toBe('Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.')
  })
})
