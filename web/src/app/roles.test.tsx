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

    expect(await screen.findByRole('button', { name: 'Yeni müşteri' })).toBeTruthy()
  })

  it('hides write actions from a viewer', async () => {
    renderApp('/customers', 'Viewer')

    expect(await screen.findByText('Henüz müşteri yok.')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Yeni müşteri' })).toBeNull()
  })

  it('returns to the login page when the API rejects the token', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(401, { code: 'Unauthorized' })))

    const router = renderApp('/customers', 'Operator')

    expect(await screen.findByRole('button', { name: 'Giriş yap' })).toBeTruthy()
    expect(router.state.location.pathname).toBe('/login')
  })
})
