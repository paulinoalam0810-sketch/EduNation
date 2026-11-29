import type { CurrentUser } from '../../app/auth-context'

type InstitutionMemberAccessUser = Pick<CurrentUser, 'roles' | 'institutionRole'>

export function canManageInstitutionMembers(
  user: InstitutionMemberAccessUser | null | undefined,
): boolean {
  if (!user) return false

  return user.roles.some(role => role === 'Owner' || role === 'Admin' || role === 'SuperAdmin')
    || user.institutionRole === 'Owner'
    || user.institutionRole === 'Admin'
}
