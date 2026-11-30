import type { AuthContextValue } from './app/auth-context'

export const testAuthValue: AuthContextValue = {
  user: {
    id: 'test-admin',
    email: 'admin@example.test',
    roles: ['InstitutionAdmin'],
    institutionId: 'test-institution',
    institutionRole: 'Admin',
  },
  isLoading: false,
  signIn: async () => { throw new Error('Sign-in is not available in component tests.') },
  completeLogin: async () => {},
  switchInstitution: async () => {},
  signOut: async () => {},
}
