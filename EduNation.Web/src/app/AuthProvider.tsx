import { useCallback, useEffect, useMemo, useState } from 'react'
import { apiRequest, loginRequest, refreshAccessToken, type LoginResult } from '../services/api'
import { setAccessToken, setActiveInstitutionId } from '../services/auth-session'
import { AuthContext, type CurrentUser } from './auth-context'

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  const loadCurrentUser = useCallback(async () => {
    const current = await apiRequest<CurrentUser>('/auth/me')
    setUser(current)
  }, [])

  useEffect(() => {
    let active = true
    async function restoreSession() {
      try {
        const restored = await refreshAccessToken()
        if (restored && active) await loadCurrentUser()
      } catch {
        setAccessToken(null)
        if (active) setUser(null)
      } finally {
        if (active) setIsLoading(false)
      }
    }
    void restoreSession()
    return () => { active = false }
  }, [loadCurrentUser])

  const completeLogin = useCallback(async (result: LoginResult) => {
    if (!result.token) throw new Error('La API no devolvió una sesión válida.')
    setAccessToken(result.token)
    setActiveInstitutionId(result.activeInstitutionId ?? null)
    await loadCurrentUser()
  }, [loadCurrentUser])

  const switchInstitution = useCallback(async (institutionId: string, reason?: string) => {
    const result = await apiRequest<LoginResult>('/auth/switch-institution', {
      method: 'POST',
      headers: { 'X-Institution-Id': institutionId },
      body: JSON.stringify({ institutionId, reason }),
    })
    if (!result.token) throw new Error('No fue posible cambiar de institución.')
    setAccessToken(result.token)
    setActiveInstitutionId(institutionId)
    await loadCurrentUser()
  }, [loadCurrentUser])

  const signOut = useCallback(async () => {
    try {
      await apiRequest<void>('/auth/logout', { method: 'POST' }, false)
    } finally {
      setAccessToken(null)
      setActiveInstitutionId(null)
      setUser(null)
    }
  }, [])

  const value = useMemo(() => ({
    user,
    isLoading,
    signIn: loginRequest,
    completeLogin,
    switchInstitution,
    signOut,
  }), [user, isLoading, completeLogin, switchInstitution, signOut])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
