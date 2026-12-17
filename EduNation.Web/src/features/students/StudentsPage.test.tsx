import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthContext } from '../../app/auth-context'
import { testAuthValue } from '../../test-auth-value'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { StudentsPage } from './StudentsPage'
import { createStudent, deactivateStudent, getStudents, updateStudent } from './students-api'

vi.mock('./students-api', () => ({
  getStudents: vi.fn(),
  createStudent: vi.fn(),
  updateStudent: vi.fn(),
  deactivateStudent: vi.fn(),
}))

const getStudentsMock = vi.mocked(getStudents)
const updateStudentMock = vi.mocked(updateStudent)
const deactivateStudentMock = vi.mocked(deactivateStudent)

function renderStudentsPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<AuthContext.Provider value={testAuthValue}><QueryClientProvider client={client}><StudentsPage /></QueryClientProvider></AuthContext.Provider>)
}

describe('StudentsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(createStudent).mockResolvedValue({} as Awaited<ReturnType<typeof createStudent>>)
    updateStudentMock.mockResolvedValue({} as Awaited<ReturnType<typeof updateStudent>>)
    deactivateStudentMock.mockResolvedValue(undefined)
    getStudentsMock.mockResolvedValue({
      items: [{
        id: 'student-1',
        firstName: 'Ana',
        lastName: 'Pérez',
        email: 'ana@example.com',
        dateOfBirth: '2012-04-18',
        createdAt: '2026-11-28T12:00:00Z',
        isActive: true,
      }],
      pageNumber: 1,
      pageSize: 10,
      totalCount: 1,
    })
  })

  it('loads and displays students from the API', async () => {
    renderStudentsPage()
    expect(await screen.findByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByText('ana@example.com')).toBeInTheDocument()
    expect(screen.getByText('ana@example.com').closest('td')).toHaveAttribute('data-label', 'Correo electrónico')
    expect(screen.getByText('Activo')).toBeInTheDocument()
  })

  it('sends the search term to the paged API query', async () => {
    renderStudentsPage()
    await screen.findByText('Ana Pérez')
    fireEvent.change(screen.getByRole('textbox', { name: 'Buscar estudiantes' }), {
      target: { value: 'Ana' },
    })
    await waitFor(() => expect(getStudentsMock).toHaveBeenLastCalledWith('Ana', 1, 10))
  })

  it('opens the student registration form', async () => {
    renderStudentsPage()
    await screen.findByText('Ana Pérez')
    fireEvent.click(screen.getByRole('button', { name: 'Nuevo estudiante' }))
    expect(screen.getByRole('heading', { name: 'Registrar estudiante' })).toBeInTheDocument()
    expect(screen.getByLabelText('Nombre')).toBeInTheDocument()
    expect(screen.getByLabelText('Fecha de nacimiento')).toBeInTheDocument()
  })

  it('loads existing data into the edit form and submits an update', async () => {
    renderStudentsPage()
    await screen.findByText('Ana Pérez')
    fireEvent.click(screen.getByRole('button', { name: 'Editar Ana Pérez' }))
    expect(screen.getByRole('heading', { name: 'Editar estudiante' })).toBeInTheDocument()
    expect(screen.getByLabelText('Nombre')).toHaveValue('Ana')
    fireEvent.change(screen.getByLabelText('Nombre'), { target: { value: 'Ana María' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }))
    await waitFor(() => expect(updateStudentMock).toHaveBeenCalledWith('student-1', {
      firstName: 'Ana María',
      lastName: 'Pérez',
      email: 'ana@example.com',
      dateOfBirth: '2012-04-18',
    }))
  })

  it('asks for confirmation before deactivating a student', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderStudentsPage()
    await screen.findByText('Ana Pérez')
    fireEvent.click(screen.getByRole('button', { name: 'Desactivar Ana Pérez' }))
    expect(confirm).toHaveBeenCalledOnce()
    await waitFor(() => expect(deactivateStudentMock).toHaveBeenCalledWith('student-1'))
    confirm.mockRestore()
  })
})
