import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './auth-context'

export function MessagingRoute() {
  const { user } = useAuth()
  const role = user?.institutionRole ?? user?.roles.find(item => ['Owner', 'Admin', 'Coordinator', 'Teacher', 'Student', 'Guardian'].includes(item))
  return role && !['Student', 'Guardian'].includes(role) ? <Outlet /> : <Navigate to="/" replace />
}
