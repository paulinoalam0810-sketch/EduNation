import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './auth-context'

export function ProtectedRoute() {
  const { user, isLoading } = useAuth()

  if (isLoading) {
    return <div className="auth-loading" role="status">Cargando tu sesión segura...</div>
  }

  return user ? <Outlet /> : <Navigate to="/login" replace />
}
