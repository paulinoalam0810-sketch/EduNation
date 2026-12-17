import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './auth-context'

export function MessagingRoute() {
  const { user } = useAuth()
  const role = user?.institutionRole ?? user?.roles.find(item => ['Owner', 'Admin', 'Coordinator', 'Teacher', 'Student', 'Tutor'].includes(item))
  return role && !['Student', 'Tutor'].includes(role) ? <Outlet /> : <Navigate to="/" replace />
}
