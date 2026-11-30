import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from './auth-context'
import { StaffRoute } from './StaffRoute'

function renderRoute(role: string, roles: string[] = []) {
  const auth: AuthContextValue = {
    user: { id: 'test-user', email: 'user@example.test', roles, institutionId: 'institution-1', institutionRole: role },
    isLoading: false,
    signIn: vi.fn() as AuthContextValue['signIn'],
    completeLogin: vi.fn(),
    switchInstitution: vi.fn(),
    signOut: vi.fn(),
  }
  return render(
    <AuthContext.Provider value={auth}>
      <MemoryRouter initialEntries={['/students']}>
        <Routes>
          <Route path="/" element={<p>Portal personal</p>} />
          <Route element={<StaffRoute />}>
            <Route path="/students" element={<p>Gestión institucional</p>} />
          </Route>
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('StaffRoute', () => {
  it.each(['Student', 'Teacher', 'Guardian'])('redirects %s away from institutional modules', async role => {
    renderRoute(role)
    expect(await screen.findByText('Portal personal')).toBeInTheDocument()
    expect(screen.queryByText('Gestión institucional')).not.toBeInTheDocument()
  })

  it('allows institutional staff to access management modules', () => {
    renderRoute('Admin')
    expect(screen.getByText('Gestión institucional')).toBeInTheDocument()
  })

  it('uses the active institution role when the account has other global roles', () => {
    renderRoute('Admin', ['Student'])
    expect(screen.getByText('Gestión institucional')).toBeInTheDocument()
  })
})
