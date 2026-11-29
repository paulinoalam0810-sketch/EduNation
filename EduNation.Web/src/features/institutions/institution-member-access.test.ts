import { describe, expect, it } from 'vitest'
import { canManageInstitutionMembers } from './institution-member-access'

describe('canManageInstitutionMembers', () => {
  it.each(['Owner', 'Admin', 'SuperAdmin'])('allows the %s global role', role => {
    expect(canManageInstitutionMembers({ roles: [role], institutionRole: null })).toBe(true)
  })

  it.each(['Owner', 'Admin'])('allows the %s institutional role', institutionRole => {
    expect(canManageInstitutionMembers({ roles: [], institutionRole })).toBe(true)
  })

  it.each(['Coordinator', 'Teacher', 'Student', 'Guardian'])('denies the %s role', role => {
    expect(canManageInstitutionMembers({ roles: [role], institutionRole: role })).toBe(false)
  })

  it('denies unauthenticated users', () => {
    expect(canManageInstitutionMembers(null)).toBe(false)
    expect(canManageInstitutionMembers(undefined)).toBe(false)
  })
})
