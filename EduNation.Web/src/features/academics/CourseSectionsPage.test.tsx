import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { TestAuthProvider } from '../../test-utils'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { CourseSectionsPage } from './CourseSectionsPage'
import {
  getCourseSections, getInstitutionSubjects, getSectionCourses,
  getSectionPeriods, getSectionTeachers,
} from './course-sections-api'

vi.mock('./course-sections-api', () => ({
  getCourseSections: vi.fn(),
  getInstitutionSubjects: vi.fn(),
  getSectionCourses: vi.fn(),
  getSectionPeriods: vi.fn(),
  getSectionTeachers: vi.fn(),
  createCourseSection: vi.fn(),
  updateCourseSection: vi.fn(),
  deactivateCourseSection: vi.fn(),
}))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<TestAuthProvider><MemoryRouter><QueryClientProvider client={client}><CourseSectionsPage /></QueryClientProvider></MemoryRouter></TestAuthProvider>)
}

describe('CourseSectionsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getCourseSections).mockResolvedValue([])
    vi.mocked(getInstitutionSubjects).mockResolvedValue([{ id: 'subject-1', displayName: 'Matemáticas', isEnabled: true }])
    vi.mocked(getSectionCourses).mockResolvedValue([{ id: 'course-1', name: 'Matemáticas general', code: 'MAT', isActive: true }])
    vi.mocked(getSectionPeriods).mockResolvedValue([{ id: 'period-1', name: '2026-2027', code: '26-27', isActive: true }])
    vi.mocked(getSectionTeachers).mockResolvedValue([{ id: 'teacher-1', firstName: 'Ana', lastName: 'Pérez', isActive: true }])
  })

  it('loads section management and opens the form', async () => {
    renderPage()
    expect(await screen.findByText('No hay secciones para mostrar')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Nueva sección' }))
    expect(screen.getByRole('heading', { name: 'Registrar sección' })).toBeInTheDocument()
    expect(screen.getByLabelText('Asignatura institucional')).toBeInTheDocument()
  })

  it('offers only enabled institution subjects', async () => {
    vi.mocked(getInstitutionSubjects).mockResolvedValue([
      { id: 'subject-1', displayName: 'Matemáticas', isEnabled: true },
      { id: 'subject-2', displayName: 'Deshabilitada', isEnabled: false },
    ])
    renderPage()
    fireEvent.click(await screen.findByRole('button', { name: 'Nueva sección' }))
    expect(screen.getByRole('option', { name: 'Matemáticas' })).toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'Deshabilitada' })).not.toBeInTheDocument()
  })
})
