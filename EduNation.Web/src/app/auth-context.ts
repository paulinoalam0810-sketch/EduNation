import { createContext, useContext } from 'react'

export type CurrentUser = {
  id: string
  email: string
  roles: string[]
  institutionId: string | null
  institutionRole: string | null
}

export type AuthContextValue = {
  user: CurrentUser | null
  isLoading: boolean
  signIn: typeof import('../services/api').loginRequest
  completeLogin: (result: import('../services/api').LoginResult) => Promise<void>
  switchInstitution: (institutionId: string, reason?: string) => Promise<void>
  signOut: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth debe utilizarse dentro de AuthProvider.')
  return context
}

export function useActiveInstitutionId() {
  const context = useContext(AuthContext)
  return context?.user?.institutionId ?? ''
}
