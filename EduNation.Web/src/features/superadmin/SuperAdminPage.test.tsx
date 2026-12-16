import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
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
      if (path.startsWith('/superadmin/institutions/') && init?.method === 'PUT') return {
        id: 'inst-1', name: 'Colegio Actualizado', code: 'DEMO', createdAt: '2026-01-01T00:00:00Z', isActive: true,
      } as never
      if (path === '/superadmin/institutions/inst-1/deactivate' && init?.method === 'POST') return undefined as never
      if (path === '/superadmin/access-grants/grant-1/revoke' && init?.method === 'POST') return undefined as never
      if (path === '/superadmin/access-grants') return [{
        id: 'grant-1', userId: 'user-1', userEmail: 'operator@example.test', institutionId: 'inst-1',
        reason: 'Soporte autorizado temporal', createdAt: '2026-01-01T10:00:00Z',
        expiresAt: '2027-01-01T10:00:00Z', revokedAt: null,
      }] as never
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

  it('shows global institution metrics, access grants and audit events', async () => {
    renderPage()
    expect(await screen.findByRole('heading', { name: 'Panel SuperAdmin' })).toBeInTheDocument()
    expect(await screen.findByText('Colegio Demo')).toBeInTheDocument()
    expect(await screen.findByText('operator@example.test')).toBeInTheDocument()
    expect(screen.getByText('InstitutionCreated')).toBeInTheDocument()
    expect(screen.getByText('Alta inicial autorizada')).toBeInTheDocument()
    expect(apiRequest).toHaveBeenCalledWith('/institutions')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/audit?page=1&pageSize=20')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/access-grants')
  })

  it('creates an institution only after collecting an auditable reason', async () => {
    renderPage()
    await screen.findByText('Colegio Demo')
    fireEvent.change(screen.getByLabelText('Nombre de la institución'), { target: { value: 'Nuevo Colegio' } })
    fireEvent.change(screen.getByLabelText('Código institucional'), { target: { value: 'NUEVO' } })
    fireEvent.change(screen.getByLabelText('Motivo (10–500 caracteres)'), { target: { value: 'Registro solicitado por soporte' } })
    fireEvent.click(screen.getByRole('button', { name: 'Registrar institución' }))
    await screen.findByRole('status')
    expect(apiRequest).toHaveBeenCalledWith('/institutions', {
      method: 'POST', body: JSON.stringify({ name: 'Nuevo Colegio', code: 'NUEVO', reason: 'Registro solicitado por soporte' }),
    })
  })

  it('renames an institution only with an auditable reason', async () => {
    renderPage()
    await screen.findByText('Colegio Demo')
    fireEvent.click(screen.getByRole('button', { name: 'Editar' }))
    fireEvent.change(screen.getByLabelText('Nombre institucional'), { target: { value: 'Colegio Actualizado' } })
    fireEvent.change(screen.getAllByLabelText('Motivo (10–500 caracteres)')[1], { target: { value: 'Actualización solicitada por la dirección' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }))
    await screen.findByText('Auditoría global')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/institutions/inst-1', {
      method: 'PUT', body: JSON.stringify({ name: 'Colegio Actualizado', reason: 'Actualización solicitada por la dirección' }),
    })
  })

  it('requires confirmation and an audit reason before deactivating an institution', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderPage()
    await screen.findByText('Colegio Demo')
    fireEvent.click(screen.getByRole('button', { name: 'Desactivar' }))
    fireEvent.change(screen.getByLabelText('Motivo obligatorio (10–500 caracteres)'), { target: { value: 'Cierre institucional solicitado formalmente' } })
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar desactivación' }))
    expect(confirm).toHaveBeenCalled()
    await screen.findByText('Auditoría global')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/institutions/inst-1/deactivate', {
      method: 'POST', body: JSON.stringify({ reason: 'Cierre institucional solicitado formalmente' }),
    })
    confirm.mockRestore()
  })

  it('revokes a temporary SuperAdmin grant with a mandatory reason', async () => {
    renderPage()
    await screen.findByText('operator@example.test')
    fireEvent.click(screen.getByRole('button', { name: 'Revocar' }))
    fireEvent.change(screen.getByLabelText('Motivo obligatorio (10–500 caracteres)'), { target: { value: 'Acceso temporal ya no requerido' } })
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar revocación' }))
    await screen.findByText('Auditoría global')
    expect(apiRequest).toHaveBeenCalledWith('/superadmin/access-grants/grant-1/revoke', {
      method: 'POST', body: JSON.stringify({ reason: 'Acceso temporal ya no requerido' }),
    })
  })
})
