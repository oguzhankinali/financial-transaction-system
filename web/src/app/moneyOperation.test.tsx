import { fireEvent, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { jsonResponse } from '@/test/jsonResponse'
import { renderApp } from '@/test/renderApp'

type Outcome = () => Response

const created: Outcome = () => jsonResponse(201, { id: 7, referenceNo: 'TRX-1', amount: 100 })
const rejected: Outcome = () =>
  jsonResponse(422, { code: 'InsufficientBalance', title: 'Hesap bakiyesi yetersiz.' })
const busy: Outcome = () => jsonResponse(409, { code: 'ConcurrencyConflict', title: 'Tekrar deneyin.' })
const broken: Outcome = () => jsonResponse(500, { code: 'Unexpected', title: 'Beklenmeyen hata.' })
const offline: Outcome = () => {
  throw new TypeError('Failed to fetch')
}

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

async function submit(expectedText: string) {
  fireEvent.click(screen.getByRole('button', { name: 'İşlemi gönder' }))
  await screen.findByText(expectedText, { exact: false })
}

function openForm() {
  renderApp('/money', 'Operator')
  type('Hesap ID', '1')
  type('Tutar (TL)', '100')
}

describe('money operation retries', () => {
  it('reuses the key while the result is unknown or the account is busy', async () => {
    const keys = stubApi(offline, busy, broken, created)
    openForm()

    await submit('Sunucuya ulaşılamadı')
    await submit('Tekrar deneyin.')
    await submit('Beklenmeyen hata.')
    await submit('İşlem tamamlandı')

    expect(keys).toHaveLength(4)
    expect(keys[0]).toBeTruthy()
    expect(new Set(keys).size).toBe(1)
  })

  it('uses a new key after a field changes', async () => {
    const keys = stubApi(offline, created)
    openForm()

    await submit('Sunucuya ulaşılamadı')
    type('Tutar (TL)', '200')
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
  })

  it('uses a new key after the server recorded a failed transaction', async () => {
    const keys = stubApi(rejected, created)
    openForm()

    await submit('Hesap bakiyesi yetersiz.')
    await submit('İşlem tamamlandı')

    expect(keys[1]).not.toBe(keys[0])
  })

  it('clears the amount after success and does not send it again', async () => {
    const keys = stubApi(created)
    openForm()

    await submit('İşlem tamamlandı')
    await submit('Tutarı 1250 veya 1250,50 biçiminde yazın')

    expect((screen.getByLabelText('Tutar (TL)') as HTMLInputElement).value).toBe('')
    expect(keys).toHaveLength(1)
  })
})
