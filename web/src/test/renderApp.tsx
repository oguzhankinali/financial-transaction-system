import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { startSession } from '@/shared/session/sessionStore'
import { routes } from '@/app/routes'

export function renderApp(path: string, role: 'Operator' | 'Viewer') {
  startSession({
    userName: 'test',
    role,
    accessToken: 'test-token',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
  })

  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )

  return router
}
