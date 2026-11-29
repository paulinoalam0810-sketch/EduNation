import { apiRequest } from '../../services/api'

export type InstitutionMember = {
  userId: string
  email: string
  primaryRole: string
  status: 'Active' | 'Suspended' | 'Revoked' | string
  createdAt: string
  roles: string[]
}

export type InstitutionRole = {
  id: string
  name: string
  description: string | null
  isSystem: boolean
}

export type InstitutionInvitation = {
  id: string
  email: string
  roleName: string
  status: 'Pending' | 'Accepted' | 'Revoked' | 'Expired' | string
  invitedByEmail: string
  createdAt: string
  expiresAt: string
}

export type InvitationCreated = {
  id: string
  email: string
  expiresAt: string
  emailDelivered: boolean
  emailQueued: boolean
}

const base = (institutionId: string) => `/institutions/${institutionId}`

export const getInstitutionMembers = (institutionId: string) =>
  apiRequest<InstitutionMember[]>(`${base(institutionId)}/users`)

export const getInstitutionRoles = (institutionId: string) =>
  apiRequest<InstitutionRole[]>(`${base(institutionId)}/roles`)

export const getInstitutionInvitations = (institutionId: string) =>
  apiRequest<InstitutionInvitation[]>(`${base(institutionId)}/invitations`)

export const createInstitutionInvitation = (
  institutionId: string,
  input: { email: string; roleId: string },
) => apiRequest<InvitationCreated>(`${base(institutionId)}/invitations`, {
  method: 'POST',
  body: JSON.stringify(input),
})

export const revokeInstitutionInvitation = (institutionId: string, invitationId: string) =>
  apiRequest<void>(`${base(institutionId)}/invitations/${invitationId}`, { method: 'DELETE' })

export const transferInstitutionOwnership = (institutionId: string, targetUserId: string) =>
  apiRequest<void>(`${base(institutionId)}/members/ownership/transfer`, {
    method: 'POST',
    body: JSON.stringify({ targetUserId }),
  })

export const replaceInstitutionMemberRoles = (
  institutionId: string,
  userId: string,
  roleIds: string[],
) => apiRequest<void>(`${base(institutionId)}/members/${encodeURIComponent(userId)}/roles`, {
  method: 'PUT',
  body: JSON.stringify({ roleIds }),
})

export const changeInstitutionMemberStatus = (
  institutionId: string,
  userId: string,
  action: 'suspend' | 'reactivate' | 'revoke',
) => apiRequest<void>(
  `${base(institutionId)}/members/${encodeURIComponent(userId)}/${action}`,
  { method: 'POST' },
)
