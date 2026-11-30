import { apiRequest } from '../../services/api'

export type InstitutionRole = {
  id: string
  name: string
  description: string | null
  isSystem: boolean
}

export type PermissionDefinition = {
  code: string
  name: string
  category: string
  description: string
}

const base = (institutionId: string) => `/institutions/${institutionId}`

export const getInstitutionRoles = (institutionId: string) =>
  apiRequest<InstitutionRole[]>(`${base(institutionId)}/roles`)

export const getPermissionCatalog = (institutionId: string) =>
  apiRequest<PermissionDefinition[]>(`${base(institutionId)}/permissions`)

export const getRolePermissions = (institutionId: string, roleId: string) =>
  apiRequest<string[]>(`${base(institutionId)}/roles/${roleId}/permissions`)

export const createInstitutionRole = (
  institutionId: string,
  input: { name: string; description: string | null },
) => apiRequest<InstitutionRole>(`${base(institutionId)}/roles`, {
  method: 'POST',
  body: JSON.stringify(input),
})

export const renameInstitutionRole = (
  institutionId: string,
  roleId: string,
  input: { name: string; description: string | null },
) => apiRequest<void>(`${base(institutionId)}/roles/${roleId}`, {
  method: 'PUT',
  body: JSON.stringify(input),
})

export const replaceRolePermissions = (
  institutionId: string,
  roleId: string,
  permissionCodes: string[],
) => apiRequest<void>(`${base(institutionId)}/roles/${roleId}/permissions`, {
  method: 'PUT',
  body: JSON.stringify({ permissionCodes }),
})

export const deactivateInstitutionRole = (institutionId: string, roleId: string) =>
  apiRequest<void>(`${base(institutionId)}/roles/${roleId}`, { method: 'DELETE' })
