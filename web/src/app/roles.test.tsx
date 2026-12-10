import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse } from '@/test/jsonResponse'
import { renderApp } from '@/test/renderApp'

const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0 }

describe('role visibility', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(200, emptyPage)))
  })

  it('shows write actions to an operator', async () => {
    renderApp('/customers', 'Operator')

    expect(await screen.findByRole('link', { name: 'Para İşlemleri' })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Yeni müşteri' })).toBeTruthy()
  })

  it('hides write actions from a viewer', async () => {
    renderApp('/customers', 'Viewer')

    expect(await screen.findByText('Henüz müşteri yok.')).toBeTruthy()
    expect(screen.queryByRole('link', { name: 'Para İşlemleri' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Yeni müşteri' })).toBeNull()
  })

  it('does not open the money page for a viewer who types the address', async () => {
    const router = renderApp('/money', 'Viewer')

    expect(await screen.findByText('Henüz müşteri yok.')).toBeTruthy()
    expect(router.state.location.pathname).toBe('/customers')
  })

  it('returns to the login page when the API rejects the token', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(401, { code: 'Unauthorized' })))

    const router = renderApp('/customers', 'Operator')

    expect(await screen.findByRole('button', { name: 'Giriş yap' })).toBeTruthy()
    expect(router.state.location.pathname).toBe('/login')
  })
})
