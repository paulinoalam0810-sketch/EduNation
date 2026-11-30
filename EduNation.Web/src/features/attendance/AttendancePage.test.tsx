import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthContext } from '../../app/auth-context'
import { testAuthValue } from '../../test-auth-value'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AttendancePage } from './AttendancePage'
import { createAttendance, getAttendanceSessions, getSectionAttendance, getSectionEnrollments, getSectionAttendanceSummary, updateAttendance } from './attendance-api'
import { getCourseSections, getSectionCourses, getSectionPeriods } from '../academics/course-sections-api'
import { getStudents } from '../students/students-api'

vi.mock('./attendance-api', () => ({
  getAttendanceSessions: vi.fn(), getSectionAttendance: vi.fn(), getSectionEnrollments: vi.fn(),
  getSectionAttendanceSummary: vi.fn(), createAttendanceSession: vi.fn(), createAttendance: vi.fn(), updateAttendance: vi.fn(),
}))
vi.mock('../academics/course-sections-api', () => ({ getCourseSections: vi.fn(), getSectionCourses: vi.fn(), getSectionPeriods: vi.fn() }))
vi.mock('../students/students-api', () => ({ getStudents: vi.fn() }))
function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  client.setQueryData(['attendance-sections', 'test-institution'], [{ id: 'section-1', courseId: 'course-1', institutionSubjectId: 'subject-1', academicPeriodId: 'period-1', teacherId: null, code: 'MAT-A', name: 'Grupo A', capacity: 20, createdAt: '', isActive: true }])
  client.setQueryData(['attendance-periods', 'test-institution'], [{ id: 'period-1', name: '2026-2027', code: '26-27', isActive: true }])
  client.setQueryData(['attendance-courses', 'test-institution'], [{ id: 'course-1', name: 'Matemáticas', code: 'MAT', isActive: true }])
  client.setQueryData(['attendance-students', 'test-institution'], [{ id: 'student-1', firstName: 'Ana', lastName: 'Pérez', email: 'ana@example.com', dateOfBirth: '2010-01-01', createdAt: '', isActive: true }])
  return render(<AuthContext.Provider value={testAuthValue}><QueryClientProvider client={client}><AttendancePage /></QueryClientProvider></AuthContext.Provider>)
}
describe('AttendancePage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getCourseSections).mockResolvedValue([{ id: 'section-1', courseId: 'course-1', institutionSubjectId: 'subject-1', academicPeriodId: 'period-1', teacherId: null, code: 'MAT-A', name: 'Grupo A', capacity: 20, createdAt: '', isActive: true }])
    vi.mocked(getSectionCourses).mockResolvedValue([{ id: 'course-1', name: 'Matemáticas', code: 'MAT', isActive: true }])
    vi.mocked(getSectionPeriods).mockResolvedValue([{ id: 'period-1', name: '2026-2027', code: '26-27', isActive: true }])
    vi.mocked(getStudents).mockResolvedValue({ items: [{ id: 'student-1', firstName: 'Ana', lastName: 'Pérez', email: 'ana@example.com', dateOfBirth: '2010-01-01', createdAt: '', isActive: true }], pageNumber: 1, pageSize: 100, totalCount: 1 })
    vi.mocked(getSectionEnrollments).mockResolvedValue([{ id: 'enrollment-1', studentId: 'student-1', courseSectionId: 'section-1', enrolledAt: '', status: 0, createdAt: '' }])
    vi.mocked(getAttendanceSessions).mockResolvedValue([])
    vi.mocked(getSectionAttendance).mockResolvedValue([])
    vi.mocked(getSectionAttendanceSummary).mockResolvedValue({ courseSectionId: 'section-1', activeEnrollmentCount: 1, totalRecords: 0, presentCount: 0, absentCount: 0, lateCount: 0, excusedCount: 0, attendanceRate: null })
  })
  it('loads active sections and prompts for a session when none exists', async () => {
    const user = userEvent.setup()
    renderPage()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Sección académica' }), 'section-1')
    expect(await screen.findByRole('heading', { name: 'Crear sesión de asistencia' })).toBeInTheDocument()
    expect(screen.getByLabelText('Hora de inicio')).toHaveValue('08:00')
  })
  it('shows the roster and four attendance statuses for an existing session', async () => {
    vi.mocked(getAttendanceSessions).mockResolvedValue([{ id: 'session-1', courseSectionId: 'section-1', sessionDate: '2026-11-28', startTime: '08:00:00', topic: 'Matemáticas', createdAt: '' }])
    const user = userEvent.setup()
    renderPage()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Sección académica' }), 'section-1')
    expect(await screen.findByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Asistencia de Ana' })).toHaveValue('0')
    expect(screen.getByText('Tardanzas')).toBeInTheDocument()
  })
  it('updates an existing attendance record when its status changes', async () => {
    vi.mocked(getAttendanceSessions).mockResolvedValue([{ id: 'session-1', courseSectionId: 'section-1', sessionDate: '2026-11-28', startTime: '08:00:00', topic: null, createdAt: '' }])
    vi.mocked(getSectionAttendance).mockResolvedValue([{ id: 'attendance-1', enrollmentId: 'enrollment-1', attendanceSessionId: 'session-1', date: '2026-11-28', status: 0, createdAt: '' }])
    const user = userEvent.setup()
    renderPage()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Sección académica' }), 'section-1')
    const status = await screen.findByRole('combobox', { name: 'Asistencia de Ana' })
    await user.selectOptions(status, '1')
    await user.click(screen.getByRole('button', { name: 'Guardar asistencia' }))
    await waitFor(() => expect(updateAttendance).toHaveBeenCalledWith('attendance-1', 1))
    expect(createAttendance).not.toHaveBeenCalled()
  })
})
