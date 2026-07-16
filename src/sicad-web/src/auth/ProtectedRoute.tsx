import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { Role } from '../types'
import { useAuth } from './AuthContext'
import { LoadingState } from '../components/DataState'

export function ProtectedRoute({ roles }: { roles?: Role[] }) {
  const { user, isAuthenticated, isLoading } = useAuth()
  const location = useLocation()

  if (isLoading) return <LoadingState fullPage message="Validando tu sesión…" />
  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }
  if (roles && user && !roles.includes(user.rol)) return <Navigate to="/sin-permiso" replace />
  return <Outlet />
}
