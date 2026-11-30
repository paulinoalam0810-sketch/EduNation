import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './auth-context'

const personalRoles = ['Student', 'Teacher', 'Guardian']

export function StaffRoute() {
  const { user } = useAuth()
  const role = user?.institutionRole
  const isPersonalPortal = role != null
    ? personalRoles.includes(role)
    : (user?.roles.some(item => personalRoles.includes(item)) ?? false)

  return isPersonalPortal ? <Navigate to="/" replace /> : <Outlet />
}
