import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { SuperAdminPage } from './SuperAdminPage'
import { apiRequest } from '../../services/api'

const mockedUser = {
  id: 'root-1', email: 'root@example.com', roles: ['SuperAdmin'], institutionId: null, institutionRole: null,
}
vi.mock('../../app/auth-context', () => ({ useAuth: () => ({ user: mockedUser }) }))
vi.mock('../../services/api', () => ({ apiRequest: vi.fn() }))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <MemoryRouter initialEntries={['/superadmin']}>
      <QueryClientProvider client={client}>
        <Routes><Route path="/superadmin" element={<SuperAdminPage />} /><Route path="/" element={<p>Inicio</p>} /></Routes>
      </QueryClientProvider>
    </MemoryRouter>,
  )
}

describe('SuperAdminPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(apiRequest).mockImplementation(async (path, init) => {
      if (path === '/institutions' && init?.method === 'POST') return {
        id: 'inst-2', name: 'Nuevo Colegio', code: 'NUEVO', createdAt: '2026-01-03T00:00:00Z', isActive: true,
      } as never
      if (path === '/institutions') return [{
        id: 'inst-1', name: 'Colegio Demo', code: 'DEMO', country: 'República Dominicana',
        createdAt: '2026-01-01T00:00:00Z', isActive: true,
      }] as never
      return {
        page: 1, pageSize: 20, total: 1, items: [{
          id: 'audit-1', institutionId: 'inst-1', action: 'InstitutionCreated',
          reason: 'Alta inicial autorizada', targetUserId: null, createdAt: '2026-01-02T00:00:00Z',
        }],
      } as never
    })
  })

  it('shows global institution metrics and privileged audit events', async () => {
    renderPage()
    expect(await screen.findByRole('heading', { name: 'Panel SuperAdmin' })).toBeInTheDocument()
    expect(await screen.findByText('Colegio Demo')).toBeInTheDocument()
    expect(screen.getByText('InstitutionCreated')).toBeInTheDocument()
    expect(screen.getByText('Alta inicial autorizada')).toBeInTheDocument()
    expect(apiRequest).toHaveBeenCalledWith('/institutions')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/audit?page=1&pageSize=20')
  })

  it('creates an institution only after collecting an auditable reason', async () => {
    renderPage()
    await screen.findByText('Colegio Demo')
    await screen.findByRole('heading', { name: 'Registrar institución' })
    await screen.findByLabelText('Nombre de la institución')
    const { fireEvent } = await import('@testing-library/react')
    fireEvent.change(screen.getByLabelText('Nombre de la institución'), { target: { value: 'Nuevo Colegio' } })
    fireEvent.change(screen.getByLabelText('Código institucional'), { target: { value: 'NUEVO' } })
    fireEvent.change(screen.getByLabelText('Motivo (10–500 caracteres)'), { target: { value: 'Registro solicitado por soporte' } })
    fireEvent.click(screen.getByRole('button', { name: 'Registrar institución' }))
    await screen.findByRole('status')
    expect(apiRequest).toHaveBeenCalledWith('/institutions', {
      method: 'POST', body: JSON.stringify({ name: 'Nuevo Colegio', code: 'NUEVO', reason: 'Registro solicitado por soporte' }),
    })
  })
})
