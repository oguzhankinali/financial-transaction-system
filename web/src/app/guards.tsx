import { Navigate, Outlet } from 'react-router'
import { paths } from '@/shared/paths'
import { useSession } from '@/shared/session/useSession'

export function RequireSession() {
  return useSession() ? <Outlet /> : <Navigate to={paths.login} replace />
}
