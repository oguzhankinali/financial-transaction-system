import { Navigate, Outlet } from 'react-router'
import { paths } from '@/shared/paths'
import { useCanWrite, useSession } from '@/shared/session/useSession'

export function RequireSession() {
  return useSession() ? <Outlet /> : <Navigate to={paths.login} replace />
}

export function RequireOperator() {
  return useCanWrite() ? <Outlet /> : <Navigate to={paths.customers} replace />
}
