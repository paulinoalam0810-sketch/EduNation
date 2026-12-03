import {
  getAccessToken,
  getActiveInstitutionId,
  setAccessToken,
} from './auth-session'

const apiBase = '/api'

let refreshPromise: Promise<boolean> | null = null

type ApiErrorBody = { error?: string; title?: string; detail?: string }

async function readError(response: Response) {
  const body = await response.json().catch(() => ({})) as ApiErrorBody
  return body.detail || body.error || body.title || 'No fue posible completar la solicitud.'
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  allowRefresh = true,
): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('X-EduNation-Client', 'web')
  const token = getAccessToken()
  const institutionId = getActiveInstitutionId()

  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (institutionId && !headers.has('X-Institution-Id')) headers.set('X-Institution-Id', institutionId)
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')

  const response = await fetch(`${apiBase}${path}`, {
    ...init,
    headers,
    credentials: 'include',
  })

  if (response.status === 401 && allowRefresh && token && path !== '/auth/refresh') {
    const latestToken = getAccessToken()
    if (latestToken && latestToken !== token) return apiRequest<T>(path, init, false)
    const refreshed = await refreshAccessToken()
    if (refreshed) return apiRequest<T>(path, init, false)
  }

  if (!response.ok) throw new Error(await readError(response))
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export async function apiDownload(path: string) {
  const makeRequest = () => {
    const headers = new Headers({ 'X-EduNation-Client': 'web' })
    const token = getAccessToken()
    const institutionId = getActiveInstitutionId()
    if (token) headers.set('Authorization', `Bearer ${token}`)
    if (institutionId) headers.set('X-Institution-Id', institutionId)
    return fetch(`${apiBase}${path}`, { headers, credentials: 'include' })
  }
  const tokenAtRequest = getAccessToken()
  let response = await makeRequest()
  if (response.status === 401 && tokenAtRequest) {
    if (getAccessToken() && getAccessToken() !== tokenAtRequest) {
      response = await makeRequest()
    } else if (await refreshAccessToken()) {
      response = await makeRequest()
    }
  }
  if (!response.ok) throw new Error(await readError(response))
  return response.blob()
}

export function refreshAccessToken(): Promise<boolean> {
  if (refreshPromise) return refreshPromise

  refreshPromise = (async () => {
    const institutionId = getActiveInstitutionId()
    const response = await fetch(apiBase + '/auth/refresh', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json', 'X-EduNation-Client': 'web', ...(institutionId ? { 'X-Institution-Id': institutionId } : {}) },
      body: JSON.stringify({ institutionId }),
    })
    if (!response.ok) {
      setAccessToken(null)
      return false
    }
    const result = await response.json() as { token: string }
    setAccessToken(result.token)
    return true
  })().finally(() => { refreshPromise = null })
  return refreshPromise
}

export type InstitutionOption = {
  institutionId: string
  name: string
  code: string
}

export type LoginResult = {
  token?: string
  tokenType?: string
  expiresIn?: number
  id?: string
  email?: string
  roles?: string[]
  activeInstitutionId?: string | null
  requiresMfaSetup?: boolean
  requiresMfa?: boolean
  requiresInstitutionSelection?: boolean
  institutions?: InstitutionOption[]
}

export async function loginRequest(
  email: string,
  password: string,
  options: { institutionId?: string; twoFactorCode?: string; recoveryCode?: string } = {},
) {
  const headers = new Headers({ 'Content-Type': 'application/json' })
  if (options.institutionId) headers.set('X-Institution-Id', options.institutionId)

  const response = await fetch(`${apiBase}/auth/login`, {
    method: 'POST',
    headers,
    credentials: 'include',
    body: JSON.stringify({
      email,
      password,
      institutionId: options.institutionId ?? null,
      twoFactorCode: options.twoFactorCode ?? null,
      recoveryCode: options.recoveryCode ?? null,
    }),
  })

  if (!response.ok) throw new Error(await readError(response))
  return response.json() as Promise<LoginResult>
}