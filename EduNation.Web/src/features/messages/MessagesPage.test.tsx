import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from '../../app/auth-context'
import { MessagesPage } from './MessagesPage'

const auth: AuthContextValue = {
  user: { id: 'owner-1', email: 'owner@example.test', roles: ['Owner'], institutionId: 'institution-1', institutionRole: 'Owner' },
  isLoading: false, signIn: vi.fn() as AuthContextValue['signIn'], completeLogin: vi.fn(),
  switchInstitution: vi.fn(), signOut: vi.fn(),
}
afterEach(() => vi.unstubAllGlobals())

describe('MessagesPage', () => {
  it('loads the inbox and opens a new conversation form with institutional recipients', async () => {
    vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input)
      if (url.endsWith('/messages')) return new Response(JSON.stringify([]), { status: 200 })
      if (url.includes('/messages/recipients')) return new Response(JSON.stringify([{ userId: 'teacher-1', email: 'teacher@example.test', accountType: 'Teacher' }]), { status: 200 })
      return new Response(null, { status: 404 })
    }))
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    render(<QueryClientProvider client={client}><AuthContext.Provider value={auth}><MemoryRouter><MessagesPage /></MemoryRouter></AuthContext.Provider></QueryClientProvider>)
    expect(await screen.findByText('Sin conversaciones')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /nuevo mensaje/i }))
    expect(await screen.findByText('teacher@example.test')).toBeInTheDocument()
    expect(screen.getByLabelText('Asunto')).toBeInTheDocument()
    expect(screen.getByLabelText('Mensaje')).toBeInTheDocument()
  })
})
