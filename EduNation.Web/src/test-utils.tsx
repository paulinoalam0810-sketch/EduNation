import type { ReactNode } from 'react'
import { AuthContext } from './app/auth-context'
import { testAuthValue } from './test-auth-value'

export function TestAuthProvider({ children }: { children: ReactNode }) {
  return <AuthContext.Provider value={testAuthValue}>{children}</AuthContext.Provider>
}
