import { Navigate, type RouteObject } from 'react-router'
import { paths } from '@/shared/paths'
import { RequireSession } from './guards'
import { AppLayout } from './layout/AppLayout'
import { CustomerDetailPage } from './pages/CustomerDetailPage'
import { CustomersPage } from './pages/CustomersPage'
import { LoginPage } from './pages/LoginPage'

const page = (path: string, title: string, element: RouteObject['element']): RouteObject => ({
  path,
  element,
  handle: { title },
})

export const routes: RouteObject[] = [
  { path: paths.login, element: <LoginPage /> },
  {
    element: <RequireSession />,
    children: [
      {
        element: <AppLayout />,
        children: [
          page(paths.customers, 'Müşteriler', <CustomersPage />),
          page('/customers/:customerId', 'Müşteri detayı', <CustomerDetailPage />),
          { path: '*', element: <Navigate to={paths.customers} replace /> },
        ],
      },
    ],
  },
]
