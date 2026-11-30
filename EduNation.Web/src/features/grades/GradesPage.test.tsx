import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthContext } from '../../app/auth-context'
import { testAuthValue } from '../../test-auth-value'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { GradesPage } from './GradesPage'
import { createEvaluation, createGrade, getEvaluationGrades, getEvaluations, getSectionAcademicReport, getSectionEnrollmentsForGrades, publishEvaluation } from './grades-api'
import { getCourseSections, getSectionCourses, getSectionPeriods } from '../academics/course-sections-api'
import { getStudents } from '../students/students-api'

vi.mock('./grades-api', () => ({
  createEvaluation: vi.fn(), createGrade: vi.fn(), getEvaluationGrades: vi.fn(), getEvaluations: vi.fn(),
  getSectionAcademicReport: vi.fn(), getSectionEnrollmentsForGrades: vi.fn(), publishEvaluation: vi.fn(),
  updateGrade: vi.fn(), updateEvaluation: vi.fn(), deactivateEvaluation: vi.fn(),
}))
vi.mock('../academics/course-sections-api', () => ({ getCourseSections: vi.fn(), getSectionCourses: vi.fn(), getSectionPeriods: vi.fn() }))
vi.mock('../students/students-api', () => ({ getStudents: vi.fn() }))
const section = { id: 'section-1', courseId: 'course-1', institutionSubjectId: 'subject-1', academicPeriodId: 'period-1', teacherId: null, code: 'MAT-A', name: 'Grupo A', capacity: 20, createdAt: '', isActive: true }
const evaluation = { id: 'evaluation-1', courseSectionId: 'section-1', name: 'Examen parcial', description: null, maxScore: 100, weight: 30, evaluationDate: '2026-11-28', createdAt: '', isActive: true, isPublished: false, publishedAt: null }
function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<AuthContext.Provider value={testAuthValue}><QueryClientProvider client={client}><GradesPage /></QueryClientProvider></AuthContext.Provider>)
}
async function chooseSection(user: ReturnType<typeof userEvent.setup>) {
  await screen.findByRole('option', { name: /Matemáticas/ })
  await user.selectOptions(screen.getByRole('combobox', { name: 'Sección académica' }), 'section-1')
}
describe('GradesPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getCourseSections).mockResolvedValue([section])
    vi.mocked(getSectionCourses).mockResolvedValue([{ id: 'course-1', name: 'Matemáticas', code: 'MAT', isActive: true }])
    vi.mocked(getSectionPeriods).mockResolvedValue([{ id: 'period-1', name: '2026-2027', code: '26-27', isActive: true }])
    vi.mocked(getStudents).mockResolvedValue({ items: [{ id: 'student-1', firstName: 'Ana', lastName: 'Pérez', email: 'ana@example.com', dateOfBirth: '2010-01-01', createdAt: '', isActive: true }], pageNumber: 1, pageSize: 100, totalCount: 1 })
    vi.mocked(getEvaluations).mockResolvedValue([evaluation])
    vi.mocked(getSectionEnrollmentsForGrades).mockResolvedValue([{ id: 'enrollment-1', studentId: 'student-1', courseSectionId: 'section-1', enrolledAt: '', status: 0, createdAt: '' }])
    vi.mocked(getEvaluationGrades).mockResolvedValue([])
    vi.mocked(getSectionAcademicReport).mockResolvedValue({ courseSectionId: 'section-1', activeStudentCount: 1, studentsWithPublishedGrades: 0, studentsPendingGrades: 1, classAverage: null, highestResult: null, lowestResult: null })
  })
  it('loads evaluations for the selected section and opens the grade roster', async () => {
    const user = userEvent.setup()
    renderPage()
    await chooseSection(user)
    await user.click(await screen.findByRole('button', { name: 'Examen parcial' }))
    expect(await screen.findByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar calificaciones' })).toBeDisabled()
  })
  it('creates a new evaluation using the backend contract', async () => {
    const user = userEvent.setup()
    vi.mocked(createEvaluation).mockResolvedValue({ ...evaluation, id: 'evaluation-2', name: 'Tarea 1' })
    renderPage()
    await chooseSection(user)
    await user.click(await screen.findByRole('button', { name: 'Nueva evaluación' }))
    await user.type(screen.getByLabelText('Nombre'), 'Tarea 1')
    await user.click(screen.getByRole('button', { name: 'Crear evaluación' }))
    await waitFor(() => expect(createEvaluation).toHaveBeenCalledWith(expect.objectContaining({ courseSectionId: 'section-1', name: 'Tarea 1', maxScore: 100, weight: 20 })))
  })
  it('saves a grade for an enrolled student', async () => {
    const user = userEvent.setup()
    vi.mocked(createGrade).mockResolvedValue({ id: 'grade-1', evaluationId: 'evaluation-1', enrollmentId: 'enrollment-1', score: 85, comments: null, createdAt: '', updatedAt: '' })
    renderPage()
    await chooseSection(user)
    await user.click(await screen.findByRole('button', { name: 'Examen parcial' }))
    await user.type(await screen.findByRole('spinbutton', { name: 'Nota de Ana' }), '85')
    await user.click(screen.getByRole('button', { name: 'Guardar calificaciones' }))
    await waitFor(() => expect(createGrade).toHaveBeenCalledWith({ evaluationId: 'evaluation-1', enrollmentId: 'enrollment-1', score: 85, comments: null }))
  })
  it('does not save a comment-only draft as an accidental zero grade', async () => {
    const user = userEvent.setup()
    renderPage()
    await chooseSection(user)
    await user.click(await screen.findByRole('button', { name: 'Examen parcial' }))
    await user.type(await screen.findByRole('textbox', { name: 'Comentario de Ana' }), 'Pendiente de revisión')
    await user.click(screen.getByRole('button', { name: 'Guardar calificaciones' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('debe estar entre 0 y 100')
    expect(createGrade).not.toHaveBeenCalled()
  })
  it('publishes an evaluation so it contributes to academic results', async () => {
    const user = userEvent.setup()
    vi.mocked(publishEvaluation).mockResolvedValue({ ...evaluation, isPublished: true, publishedAt: '2026-11-28T12:00:00Z' })
    renderPage()
    await chooseSection(user)
    await user.click(await screen.findByRole('button', { name: 'Examen parcial' }))
    await user.click(await screen.findByRole('button', { name: 'Publicar evaluación' }))
    await waitFor(() => expect(publishEvaluation).toHaveBeenCalledWith('evaluation-1'))
  })
})
