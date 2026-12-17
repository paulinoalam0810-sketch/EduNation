import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthContext } from '../../app/auth-context'
import { testAuthValue } from '../../test-auth-value'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { TeachersPage } from './TeachersPage'
import { createTeacher, deactivateTeacher, getTeachers, updateTeacher } from './teachers-api'

vi.mock('./teachers-api', () => ({
  getTeachers: vi.fn(),
  createTeacher: vi.fn(),
  updateTeacher: vi.fn(),
  deactivateTeacher: vi.fn(),
}))

function renderTeachersPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<AuthContext.Provider value={testAuthValue}><QueryClientProvider client={client}><TeachersPage /></QueryClientProvider></AuthContext.Provider>)
}

describe('TeachersPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(createTeacher).mockResolvedValue({} as Awaited<ReturnType<typeof createTeacher>>)
    vi.mocked(updateTeacher).mockResolvedValue({} as Awaited<ReturnType<typeof updateTeacher>>)
    vi.mocked(deactivateTeacher).mockResolvedValue(undefined)
    vi.mocked(getTeachers).mockResolvedValue({
      items: [{
        id: 'teacher-1',
        firstName: 'Carlos',
        lastName: 'Gómez',
        email: 'carlos@example.com',
        phoneNumber: '+1 809 555 0101',
        createdAt: '2026-11-28T12:00:00Z',
        isActive: true,
      }],
      pageNumber: 1,
      pageSize: 10,
      totalCount: 1,
    })
  })

  it('loads and displays teachers from the API', async () => {
    renderTeachersPage()
    expect(await screen.findByText('Carlos Gómez')).toBeInTheDocument()
    expect(screen.getByText('carlos@example.com')).toBeInTheDocument()
    expect(screen.getByText('carlos@example.com').closest('td')).toHaveAttribute('data-label', 'Correo electrónico')
    expect(screen.getByText('+1 809 555 0101')).toBeInTheDocument()
  })

  it('opens a form to register a teacher', async () => {
    renderTeachersPage()
    await screen.findByText('Carlos Gómez')
    fireEvent.click(screen.getByRole('button', { name: 'Nuevo docente' }))
    expect(screen.getByRole('heading', { name: 'Registrar docente' })).toBeInTheDocument()
    expect(screen.getByLabelText('Teléfono')).toBeInTheDocument()
  })

  it('prefills the edit form with the selected teacher', async () => {
    renderTeachersPage()
    await screen.findByText('Carlos Gómez')
    fireEvent.click(screen.getByRole('button', { name: 'Editar Carlos Gómez' }))
    expect(screen.getByRole('heading', { name: 'Editar docente' })).toBeInTheDocument()
    expect(screen.getByLabelText('Nombre')).toHaveValue('Carlos')
    expect(screen.getByLabelText('Teléfono')).toHaveValue('+1 809 555 0101')
  })

  it('requires confirmation before deactivating a teacher', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderTeachersPage()
    await screen.findByText('Carlos Gómez')
    fireEvent.click(screen.getByRole('button', { name: 'Desactivar Carlos Gómez' }))
    expect(confirm).toHaveBeenCalledOnce()
    await waitFor(() => expect(deactivateTeacher).toHaveBeenCalledWith('teacher-1'))
    confirm.mockRestore()
  })
})
