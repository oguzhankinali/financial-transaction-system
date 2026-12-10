import { act, cleanup, fireEvent, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { jsonResponse } from '@/test/jsonResponse'
import { renderApp } from '@/test/renderApp'

type Outcome = () => Response | Promise<Response>

const created: Outcome = () => jsonResponse(201, { id: 7, referenceNo: 'TRX-1', amount: 100 })
const rejected: Outcome = () =>
  jsonResponse(422, { code: 'InsufficientBalance', title: 'Hesap bakiyesi yetersiz.' })
const busy: Outcome = () => jsonResponse(409, { code: 'ConcurrencyConflict', title: 'Tekrar deneyin.' })
const keyReused: Outcome = () =>
  jsonResponse(409, { code: 'IdempotencyKeyConflict', title: 'Anahtar kullanılmış.' })
const broken: Outcome = () => jsonResponse(500, { code: 'Unexpected', title: 'Beklenmeyen hata.' })
const offline: Outcome = () => {
  throw new TypeError('Failed to fetch')
}
const noAnswer: Outcome = () => new Promise<Response>(() => {})

const RETRY = 'Aynı işlemi tekrar dene'

// Answers each write with the next outcome and records the Idempotency-Key and body it was sent with.
function stubApi(...outcomes: Outcome[]) {
  const keys: string[] = []
  const bodies: string[] = []
  vi.stubGlobal(
    'fetch',
    vi.fn(async (_url: URL, init: RequestInit) => {
      if (init.method !== 'POST') return jsonResponse(404, { title: 'Hesap bulunamadı.' })
      keys.push(new Headers(init.headers).get('Idempotency-Key')!)
      bodies.push(String(init.body))
      return outcomes.shift()!()
    }),
  )
  return { keys, bodies }
}

const type = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } })

async function press(button: string, expectedText: string) {
  fireEvent.click(await screen.findByRole('button', { name: button }))
  await screen.findByText(expectedText, { exact: false })
}

const submit = (expectedText: string) => press('İşlemi gönder', expectedText)

function fillForm() {
  type('Hesap ID', '1')
  type('Tutar (TL)', '100')
}

function openForm() {
  const router = renderApp('/money', 'Operator')
  fillForm()
  return router
}

const amountValue = () => (screen.getByLabelText('Tutar (TL)') as HTMLInputElement).value

describe('money operation retries', () => {
  it('reuses the key while the result is unknown or the account is busy', async () => {
    const { keys, bodies } = stubApi(offline, busy, broken, created)
    openForm()

    await submit('Sunucuya ulaşılamadı')
    await press(RETRY, 'Tekrar deneyin.')
    await press(RETRY, 'Beklenmeyen hata.')
    await press(RETRY, 'İşlem tamamlandı')

    expect(keys).toHaveLength(4)
    expect(keys[0]).toBeTruthy()
    expect(new Set(keys).size).toBe(1)
    expect(new Set(bodies).size).toBe(1)
    expect(amountValue()).toBe('')
  })

  it('keeps the unresolved request and its key across a reload', async () => {
    const { keys, bodies } = stubApi(noAnswer, created)
    openForm()
    await submit('Gönderiliyor')

    cleanup()
    renderApp('/money', 'Operator')
    expect(screen.queryByRole('button', { name: 'İşlemi gönder' })).toBeNull()
    await press(RETRY, 'İşlem tamamlandı')

    expect(keys[1]).toBe(keys[0])
    expect(bodies[1]).toBe(bodies[0])
    expect(JSON.parse(bodies[0])).toEqual({ amount: 100 })
  })

  it('uses a new key after the record is discarded', async () => {
    const { keys } = stubApi(offline, created)
    openForm()
    await submit('Sunucuya ulaşılamadı')

    fireEvent.click(screen.getByRole('button', { name: 'Kaydı sil' }))
    expect(amountValue()).toBe('')
    type('Tutar (TL)', '200')
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
  })

  it.each([['success', created], ['recorded failure', rejected]])('keeps the newer record when an older request ends late with a %s', async (_, lateOutcome) => {
    let answer!: (response: Response | Promise<Response>) => void
    const held: Outcome = () => new Promise<Response>((resolve) => (answer = resolve))
    stubApi(held, offline)
    const router = openForm()
    await submit('Gönderiliyor')

    // Leaving and returning shows the record of the request that is still on its way.
    await act(() => router.navigate('/customers'))
    await act(() => router.navigate('/money'))
    fireEvent.click(await screen.findByRole('button', { name: 'Kaydı sil' }))
    fillForm()
    await submit('Sunucuya ulaşılamadı')
    const newer = sessionStorage.getItem('fts.pendingOperation.test')
    expect(newer).toBeTruthy()

    await act(async () => {
      answer(lateOutcome())
      await new Promise((resolve) => setTimeout(resolve, 50))
    })

    expect(sessionStorage.getItem('fts.pendingOperation.test')).toBe(newer)
  })

  it('finds the unresolved request when the user name is typed with a space', async () => {
    const command = { operation: 'deposit', accountId: 1, targetAccountId: null, amount: 100 }
    const record = { userName: 'operator', idempotencyKey: 'key-1', command }
    sessionStorage.setItem('fts.pendingOperation.operator', JSON.stringify(record))
    const expiresAt = new Date(Date.now() + 60_000).toISOString()
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: URL) =>
        url.pathname === '/api/auth/login'
          ? jsonResponse(200, { accessToken: 'test-token', role: 'Operator', expiresAt })
          : jsonResponse(404, { title: 'Bulunamadı.' }),
      ),
    )
    renderApp('/login', null)

    type('Kullanıcı adı', 'operator ')
    type('Parola', 'test-password')
    fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    fireEvent.click(await screen.findByRole('link', { name: 'Para İşlemleri' }))

    expect(await screen.findByRole('button', { name: RETRY })).toBeTruthy()
  })

  it("does not show another user's unresolved request", () => {
    sessionStorage.setItem('fts.pendingOperation.other', '{}')
    stubApi()
    renderApp('/money', 'Operator')

    expect(screen.getByRole('button', { name: 'İşlemi gönder' })).toBeTruthy()
  })

  it.each([
    ['the server recorded a failed transaction', rejected, 'Hesap bakiyesi yetersiz.'],
    ['the key cannot be reused', keyReused, 'Anahtar kullanılmış.'],
  ])('uses a new key when %s', async (_, outcome, message) => {
    const { keys } = stubApi(outcome, created)
    openForm()

    await submit(message)
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
  })

  it('clears the amount after success and does not send it again', async () => {
    const { keys } = stubApi(created)
    openForm()

    await submit('İşlem tamamlandı')
    await submit('Tutarı 1250 veya 1250,50 biçiminde yazın')

    expect(amountValue()).toBe('')
    expect(keys).toHaveLength(1)
  })
})
