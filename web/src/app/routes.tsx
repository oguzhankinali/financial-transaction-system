import { Navigate, type RouteObject } from 'react-router'
import { paths } from '@/shared/paths'
import { RequireOperator, RequireSession } from './guards'
import { AppLayout } from './layout/AppLayout'
import { CustomerDetailPage } from './pages/CustomerDetailPage'
import { CustomersPage } from './pages/CustomersPage'
import { HistoryPage } from './pages/HistoryPage'
import { LoginPage } from './pages/LoginPage'
import { MoneyPage } from './pages/MoneyPage'
import { ReportsPage } from './pages/ReportsPage'
import { TransactionPage } from './pages/TransactionPage'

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
          {
            element: <RequireOperator />,
            children: [page(paths.money, 'Para İşlemleri', <MoneyPage />)],
          },
          page(paths.history, 'İşlem Geçmişi', <HistoryPage />),
          page('/accounts/:accountId/history', 'İşlem Geçmişi', <HistoryPage />),
          page('/transactions/:transactionId', 'İşlem detayı', <TransactionPage />),
          page(paths.reports, 'Raporlar', <ReportsPage />),
          { path: '*', element: <Navigate to={paths.customers} replace /> },
        ],
      },
    ],
  },
]
