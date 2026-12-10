import { cleanup, fireEvent, screen } from '@testing-library/react'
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

// Answers each write with the next outcome and records the Idempotency-Key it was sent with.
function stubApi(...outcomes: Outcome[]) {
  const keys: string[] = []
  vi.stubGlobal(
    'fetch',
    vi.fn(async (_url: URL, init: RequestInit) => {
      if (init.method !== 'POST') return jsonResponse(404, { title: 'Hesap bulunamadı.' })
      keys.push(new Headers(init.headers).get('Idempotency-Key')!)
      return outcomes.shift()!()
    }),
  )
  return keys
}

const type = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } })

async function press(button: string, expectedText: string) {
  fireEvent.click(await screen.findByRole('button', { name: button }))
  await screen.findByText(expectedText, { exact: false })
}

const submit = (expectedText: string) => press('İşlemi gönder', expectedText)

function openForm() {
  renderApp('/money', 'Operator')
  type('Hesap ID', '1')
  type('Tutar (TL)', '100')
}

const amountValue = () => (screen.getByLabelText('Tutar (TL)') as HTMLInputElement).value

describe('money operation retries', () => {
  it('reuses the key while the result is unknown or the account is busy', async () => {
    const keys = stubApi(offline, busy, broken, created)
    openForm()

    await submit('Sunucuya ulaşılamadı')
    await press(RETRY, 'Tekrar deneyin.')
    await press(RETRY, 'Beklenmeyen hata.')
    await press(RETRY, 'İşlem tamamlandı')

    expect(keys).toHaveLength(4)
    expect(keys[0]).toBeTruthy()
    expect(new Set(keys).size).toBe(1)
    expect(amountValue()).toBe('')
  })

  it('keeps the unresolved request and its key across a reload', async () => {
    const keys = stubApi(noAnswer, created)
    openForm()
    await submit('Gönderiliyor')

    cleanup()
    renderApp('/money', 'Operator')
    expect(screen.queryByRole('button', { name: 'İşlemi gönder' })).toBeNull()
    await press(RETRY, 'İşlem tamamlandı')

    expect(keys[1]).toBe(keys[0])
  })

  it('uses a new key after the record is discarded', async () => {
    const keys = stubApi(offline, created)
    openForm()
    await submit('Sunucuya ulaşılamadı')

    fireEvent.click(screen.getByRole('button', { name: 'Kaydı sil' }))
    expect(amountValue()).toBe('')
    type('Tutar (TL)', '200')
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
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
    const keys = stubApi(outcome, created)
    openForm()

    await submit(message)
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
  })

  it('clears the amount after success and does not send it again', async () => {
    const keys = stubApi(created)
    openForm()

    await submit('İşlem tamamlandı')
    await submit('Tutarı 1250 veya 1250,50 biçiminde yazın')

    expect(amountValue()).toBe('')
    expect(keys).toHaveLength(1)
  })
})
