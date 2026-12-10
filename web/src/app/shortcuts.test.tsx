import { fireEvent, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse } from '@/test/jsonResponse'
import { renderApp } from '@/test/renderApp'

const account = {
  id: 5,
  customerId: 1,
  accountNumber: '1234567812345678',
  balance: 10,
  isActive: true,
  createdAt: '2026-12-10T00:00:00Z',
}
const passive = { ...account, id: 6, isActive: false }
const customer = {
  id: 1,
  firstName: 'Test',
  lastName: 'Kişi',
  email: 'test@example.com',
  createdAt: '2026-12-10T00:00:00Z',
  updatedAt: '2026-12-10T00:00:00Z',
}

describe('account shortcuts', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: URL) => {
        if (url.pathname.endsWith('/customers/1/accounts')) {
          return jsonResponse(200, { items: [account, passive], page: 1, pageSize: 10, totalCount: 2 })
        }
        return jsonResponse(200, url.pathname.includes('/accounts/') ? account : customer)
      }),
    )
  })

  it('opens the money form filled with the account, offered only for active accounts', async () => {
    const router = renderApp('/customers/1', 'Operator')

    const links = await screen.findAllByRole('link', { name: 'İşlem yap' })
    expect(links).toHaveLength(1)
    fireEvent.click(links[0])

    expect(((await screen.findByLabelText('Hesap ID')) as HTMLInputElement).value).toBe('5')
    expect(router.state.location.search).toBe('?accountId=5')
  })

  it('copies the account number without spaces and says so', async () => {
    const writeText = vi.fn(async () => {})
    vi.stubGlobal('navigator', { clipboard: { writeText } })
    renderApp('/customers/1', 'Viewer')

    fireEvent.click((await screen.findAllByRole('button', { name: 'Hesap numarasını kopyala' }))[0])

    expect(await screen.findByText('Kopyalandı')).toBeTruthy()
    expect(writeText).toHaveBeenCalledWith('1234567812345678')
    expect(screen.queryByRole('link', { name: 'İşlem yap' })).toBeNull()
  })
})
