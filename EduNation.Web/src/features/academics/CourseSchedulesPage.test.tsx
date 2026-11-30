import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi, afterEach } from 'vitest'
import { TestAuthProvider } from '../../test-utils'
import { CourseSchedulesPage } from './CourseSchedulesPage'
import { createCourseSchedule, deactivateCourseSchedule, getCourseSchedules } from './course-schedules-api'
import { getCampuses } from './institution-academics-api'
import { getCourseSections, getSectionCourses } from './course-sections-api'
import type { CourseSchedule } from './course-schedules-api'

vi.mock('./course-schedules-api', () => ({
  getCourseSchedules: vi.fn(),
  createCourseSchedule: vi.fn(),
  updateCourseSchedule: vi.fn(),
  deactivateCourseSchedule: vi.fn(),
}))
vi.mock('./institution-academics-api', () => ({ getCampuses: vi.fn() }))
vi.mock('./course-sections-api', () => ({
  getCourseSections: vi.fn(),
  getSectionCourses: vi.fn(),
}))

const sampleSchedule: CourseSchedule = {
  id: 'schedule-1',
  courseSectionId: 'section-1',
  courseName: 'Matemáticas',
  sectionCode: 'A',
  sectionName: 'Grupo A',
  academicPeriodId: 'period-1',
  academicPeriodName: '2026-2027',
  teacherId: 'teacher-1',
  teacherName: 'Ana Pérez',
  campusId: 'campus-1',
  campusName: 'Campus principal',
  dayOfWeek: 1,
  startTime: '08:00:00',
  endTime: '09:00:00',
  location: 'Aula 101',
  deliveryMode: 0,
  isActive: true,
}

function renderPage() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  return render(
    <TestAuthProvider>
      <MemoryRouter>
        <QueryClientProvider client={client}>
          <CourseSchedulesPage />
        </QueryClientProvider>
      </MemoryRouter>
    </TestAuthProvider>,
  )
}

describe('CourseSchedulesPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getCourseSchedules).mockResolvedValue([])
    vi.mocked(getCourseSections).mockResolvedValue([{
      id: 'section-1',
      courseId: 'course-1',
      institutionSubjectId: 'subject-1',
      academicPeriodId: 'period-1',
      teacherId: 'teacher-1',
      code: 'A',
      name: 'Grupo A',
      capacity: 30,
      createdAt: '2026-11-29T12:00:00Z',
      isActive: true,
    }])
    vi.mocked(getSectionCourses).mockResolvedValue([{
      id: 'course-1', name: 'Matemáticas', code: 'MAT', isActive: true,
    }])
    vi.mocked(getCampuses).mockResolvedValue([{
      id: 'campus-1', code: 'MAIN', name: 'Campus principal',
      address: null, isMain: true, isActive: true,
    }])
    vi.mocked(createCourseSchedule).mockResolvedValue(sampleSchedule)
    vi.mocked(deactivateCourseSchedule).mockResolvedValue(undefined)
  })

  afterEach(() => vi.restoreAllMocks())

  it('loads the weekly schedule and displays its class details', async () => {
    vi.mocked(getCourseSchedules).mockResolvedValue([sampleSchedule])
    renderPage()

    expect(await screen.findByText('Matemáticas · Grupo A (A)')).toBeInTheDocument()
    expect(screen.getByText('Lunes')).toBeInTheDocument()
    expect(screen.getByText('08:00 – 09:00')).toBeInTheDocument()
    expect(screen.getByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByText('Campus principal · Aula 101')).toBeInTheDocument()
  })

  it('creates a schedule with normalized time values', async () => {
    renderPage()
    fireEvent.click(screen.getByRole('button', { name: 'Nuevo horario' }))
    await screen.findByRole('option', { name: 'Matemáticas · Grupo A' })
    await screen.findByRole('option', { name: 'Campus principal' })

    fireEvent.change(screen.getByLabelText('Sección académica'), { target: { value: 'section-1' } })
    fireEvent.change(screen.getByLabelText('Día de la semana'), { target: { value: '1' } })
    fireEvent.change(screen.getByLabelText('Hora de inicio'), { target: { value: '08:30' } })
    fireEvent.change(screen.getByLabelText('Hora de finalización'), { target: { value: '09:30' } })
    fireEvent.change(screen.getByLabelText('Modalidad'), { target: { value: '0' } })
    fireEvent.change(screen.getByLabelText('Campus (opcional)'), { target: { value: 'campus-1' } })
    fireEvent.change(screen.getByLabelText('Aula o ubicación'), { target: { value: '  Aula 204  ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Crear horario' }))

    await waitFor(() => expect(createCourseSchedule).toHaveBeenCalledWith({
      courseSectionId: 'section-1',
      dayOfWeek: 1,
      startTime: '08:30:00',
      endTime: '09:30:00',
      campusId: 'campus-1',
      location: 'Aula 204',
      deliveryMode: 0,
    }))
  })

  it('deactivates a schedule only after confirmation', async () => {
    vi.mocked(getCourseSchedules).mockResolvedValue([sampleSchedule])
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderPage()

    fireEvent.click(await screen.findByRole('button', { name: 'Desactivar horario A' }))

    expect(confirm).toHaveBeenCalled()
    await waitFor(() => expect(deactivateCourseSchedule).toHaveBeenCalledWith('schedule-1'))
  })
})
