import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { apiRequest } from './api'
import { getAccessToken, setAccessToken } from './auth-session'

describe('API authentication refresh', () => {
  beforeEach(() => {
    setAccessToken('expired-access-token')
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    setAccessToken(null)
  })

  it('shares one refresh request across concurrent 401 responses', async () => {
    let refreshCalls = 0
    let retriedRequests = 0

    vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.endsWith('/auth/refresh')) {
        refreshCalls += 1
        return new Response(JSON.stringify({ token: 'new-access-token' }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        })
      }

      const authorization = new Headers(init?.headers).get('Authorization')
      if (authorization === 'Bearer expired-access-token') {
        return new Response(JSON.stringify({ error: 'Unauthorized' }), { status: 401 })
      }
      if (authorization === 'Bearer new-access-token') retriedRequests += 1
      return new Response(JSON.stringify({ ok: true }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    }))

    const results = await Promise.all([
      apiRequest<{ ok: boolean }>('/students'),
      apiRequest<{ ok: boolean }>('/teachers'),
      apiRequest<{ ok: boolean }>('/courses'),
    ])

    expect(results).toEqual([{ ok: true }, { ok: true }, { ok: true }])
    expect(refreshCalls).toBe(1)
    expect(retriedRequests).toBe(3)
    expect(getAccessToken()).toBe('new-access-token')
  })
})
