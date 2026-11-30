import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { InstitutionSettingsPage } from './InstitutionSettingsPage'
import { getInstitutionProfile, updateInstitutionProfile } from './institution-settings-api'

const mockedUser = {
  id: 'user-1', email: 'owner@example.com', roles: ['Owner'], institutionId: 'institution-1', institutionRole: 'Owner',
}

vi.mock('../../app/auth-context', () => ({ useAuth: () => ({ user: mockedUser }) }))
vi.mock('./institution-settings-api', () => ({
  getInstitutionProfile: vi.fn(),
  updateInstitutionProfile: vi.fn(),
}))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<MemoryRouter><QueryClientProvider client={client}><InstitutionSettingsPage /></QueryClientProvider></MemoryRouter>)
}

const profile = {
  id: 'institution-1', name: 'Colegio Ejemplo', code: 'COLEGIO-01',
  contactEmail: 'contacto@colegio.edu', phone: '+1 809 000 0000', website: 'https://colegio.edu',
  address: 'Calle Principal 10', city: 'Santo Domingo Este', province: 'Santo Domingo',
  country: 'República Dominicana', createdAt: '2026-01-15T00:00:00Z', isActive: true,
}

describe('InstitutionSettingsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getInstitutionProfile).mockResolvedValue(profile)
    vi.mocked(updateInstitutionProfile).mockImplementation(async (_id, input) => ({ ...profile, ...input }))
  })

  it('shows institution identity and administrative shortcuts', async () => {
    renderPage()
    expect(await screen.findByRole('heading', { name: 'Colegio Ejemplo' })).toBeInTheDocument()
    expect(screen.getByText('COLEGIO-01')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Estructura académica/ })).toHaveAttribute('href', '/academics/settings')
    expect(screen.getByRole('link', { name: /Miembros y accesos/ })).toHaveAttribute('href', '/institution/members')
    expect(screen.getByRole('link', { name: /Roles y permisos/ })).toHaveAttribute('href', '/institution/roles')
  })

  it('loads and updates institutional contact details', async () => {
    renderPage()
    expect(await screen.findByDisplayValue('Colegio Ejemplo')).toBeInTheDocument()
    expect(screen.getByDisplayValue('contacto@colegio.edu')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Nombre de la institución'), { target: { value: 'Colegio Nuevo' } })
    fireEvent.change(screen.getByLabelText('Teléfono'), { target: { value: '+1 809 111 2222' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }))

    await waitFor(() => expect(updateInstitutionProfile).toHaveBeenCalledWith('institution-1', expect.objectContaining({
      name: 'Colegio Nuevo', phone: '+1 809 111 2222', contactEmail: 'contacto@colegio.edu',
    })))
    expect(await screen.findByRole('status')).toHaveTextContent('La información institucional se guardó correctamente.')
  })

  it('does not submit an empty institution name', async () => {
    renderPage()
    const nameInput = await screen.findByLabelText('Nombre de la institución')
    fireEvent.change(nameInput, { target: { value: '   ' } })
    expect(screen.getByRole('button', { name: 'Guardar cambios' })).toBeDisabled()
    expect(updateInstitutionProfile).not.toHaveBeenCalled()
  })
})
