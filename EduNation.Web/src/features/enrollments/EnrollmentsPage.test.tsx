import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { TestAuthProvider } from '../../test-utils'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { EnrollmentsPage } from './EnrollmentsPage'
import { getEnrollmentSections, getEnrollmentStudents, getEnrollments } from './enrollments-api'
import { getAcademicPeriods } from '../academics/academics-api'
import { getSectionCourses } from '../academics/course-sections-api'

vi.mock('./enrollments-api', () => ({ getEnrollmentSections: vi.fn(), getEnrollmentStudents: vi.fn(), getEnrollments: vi.fn(), getEnrollmentHistory: vi.fn(), createEnrollment: vi.fn(), cancelEnrollment: vi.fn() }))
vi.mock('../academics/academics-api', () => ({ getAcademicPeriods: vi.fn() }))
vi.mock('../academics/course-sections-api', () => ({ getSectionCourses: vi.fn() }))
function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<TestAuthProvider><MemoryRouter><QueryClientProvider client={client}><EnrollmentsPage /></QueryClientProvider></MemoryRouter></TestAuthProvider>)
}
describe('EnrollmentsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getEnrollmentSections).mockResolvedValue([{ id: 'section-1', courseId: 'course-1', institutionSubjectId: 'subject-1', academicPeriodId: 'period-1', teacherId: null, code: 'MAT-A', name: 'Grupo A', capacity: 2, createdAt: '', isActive: true }])
    vi.mocked(getEnrollmentStudents).mockResolvedValue({ items: [{ id: 'student-1', firstName: 'Ana', lastName: 'Pérez', email: 'ana@example.com', dateOfBirth: '2010-01-01', createdAt: '', isActive: true }], pageNumber: 1, pageSize: 100, totalCount: 1 })
    vi.mocked(getEnrollments).mockResolvedValue([])
    vi.mocked(getAcademicPeriods).mockResolvedValue([{ id: 'period-1', name: '2026-2027', code: '26-27', startDate: '2026-08-01', endDate: '2027-06-30', createdAt: '', isActive: true }])
    vi.mocked(getSectionCourses).mockResolvedValue([{ id: 'course-1', name: 'Matemáticas', code: 'MAT', isActive: true }])
  })
  it('shows enrollment records and opens registration form', async () => {
    renderPage()
    expect(await screen.findByText('No hay matrículas registradas')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Nueva matrícula' }))
    expect(screen.getByRole('heading', { name: 'Inscribir estudiante' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: /Ana Pérez/ })).toBeInTheDocument()
  })
  it('shows active section capacity before confirming', async () => {
    renderPage()
    fireEvent.click(await screen.findByRole('button', { name: 'Nueva matrícula' }))
    expect(screen.getByRole('option', { name: /Matemáticas — Grupo A/ })).toBeInTheDocument()
    fireEvent.change(screen.getByRole('combobox', { name: 'Sección' }), { target: { value: 'section-1' } })
    expect(screen.getByText('0 de 2 cupos ocupados.')).toBeInTheDocument()
  })
})
