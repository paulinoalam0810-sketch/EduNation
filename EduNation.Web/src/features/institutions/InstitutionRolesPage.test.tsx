import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { InstitutionRolesPage } from './InstitutionRolesPage'
import { createInstitutionRole, getInstitutionRoles, getPermissionCatalog, getRolePermissions, replaceRolePermissions } from './institution-roles-api'

const mockedUser = {
  id: 'user-1', email: 'owner@example.com', roles: ['Owner'], institutionId: 'institution-1', institutionRole: 'Owner',
}

vi.mock('../../app/auth-context', () => ({ useAuth: () => ({ user: mockedUser }) }))
vi.mock('./institution-roles-api', () => ({
  createInstitutionRole: vi.fn(), deactivateInstitutionRole: vi.fn(), getInstitutionRoles: vi.fn(),
  getPermissionCatalog: vi.fn(), getRolePermissions: vi.fn(), replaceRolePermissions: vi.fn(), renameInstitutionRole: vi.fn(),
}))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<MemoryRouter><QueryClientProvider client={client}><InstitutionRolesPage /></QueryClientProvider></MemoryRouter>)
}

describe('InstitutionRolesPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getInstitutionRoles).mockResolvedValue([{ id: 'role-1', name: 'Owner', description: null, isSystem: true }])
    vi.mocked(getPermissionCatalog).mockResolvedValue([
      { code: 'students.read', name: 'Consultar estudiantes', category: 'Académico', description: 'Ver estudiantes' },
      { code: 'students.manage', name: 'Gestionar estudiantes', category: 'Académico', description: 'Crear y editar estudiantes' },
      { code: 'roles.manage', name: 'Administrar roles', category: 'Seguridad', description: 'Gestionar perfiles' },
      { code: 'institution.settings.manage', name: 'Administrar configuración institucional', category: 'Institución', description: 'Editar datos institucionales' },
    ])
    vi.mocked(getRolePermissions).mockResolvedValue(['students.read'])
    vi.mocked(createInstitutionRole).mockResolvedValue({ id: 'role-2', name: 'Orientador', description: null, isSystem: false })
    vi.mocked(replaceRolePermissions).mockResolvedValue(undefined)
  })

  it('lists institutional roles and permission catalog', async () => {
    renderPage()
    expect(await screen.findByText('Owner')).toBeInTheDocument()
    expect(screen.getByText('Estándar del sistema')).toBeInTheDocument()
  })

  it('creates a custom role', async () => {
    renderPage()
    await screen.findByText('Owner')
    fireEvent.change(screen.getByLabelText('Nombre del rol'), { target: { value: 'Orientador' } })
    fireEvent.change(screen.getByLabelText('Descripción'), { target: { value: 'Acompañamiento estudiantil' } })
    fireEvent.click(screen.getByRole('button', { name: 'Crear rol' }))
    await waitFor(() => expect(createInstitutionRole).toHaveBeenCalledWith('institution-1', {
      name: 'Orientador', description: 'Acompañamiento estudiantil',
    }))
  })

  it('loads and saves permissions for the selected role', async () => {
    renderPage()
    await screen.findByText('Owner')
    fireEvent.click(screen.getByRole('button', { name: 'Configurar permisos de Owner' }))
    expect(await screen.findByLabelText(/Consultar estudiantes/)).toBeChecked()
    fireEvent.click(screen.getByLabelText(/Gestionar estudiantes/))
    fireEvent.click(screen.getByRole('button', { name: /Guardar permisos/ }))
    await waitFor(() => expect(replaceRolePermissions).toHaveBeenCalledWith('institution-1', 'role-1', ['students.read', 'students.manage']))
  })

  it('keeps critical Owner permissions protected', async () => {
    renderPage()
    await screen.findByText('Owner')
    fireEvent.click(screen.getByRole('button', { name: 'Configurar permisos de Owner' }))
    expect(await screen.findByLabelText(/Administrar roles/)).toBeDisabled()
    expect(screen.getByLabelText(/Administrar configuración institucional/)).toBeChecked()
    expect(screen.getByLabelText(/Administrar configuración institucional/)).toBeDisabled()
    expect(screen.getByLabelText(/Consultar estudiantes/)).not.toBeDisabled()
  })

  it('does not offer editing or deactivation for system roles', async () => {
    renderPage()
    await screen.findByText('Owner')
    expect(screen.queryByRole('button', { name: 'Editar Owner' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Desactivar Owner' })).not.toBeInTheDocument()
  })
})
