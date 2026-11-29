import { apiRequest } from '../../services/api'
import type { Enrollment } from '../enrollments/enrollments-api'
import type { PagedResult } from '../students/students-api'

export type Evaluation = {
  id: string
  courseSectionId: string
  name: string
  description: string | null
  maxScore: number
  weight: number
  evaluationDate: string
  createdAt: string
  isActive: boolean
  isPublished: boolean
  publishedAt: string | null
}
export type Grade = {
  id: string
  evaluationId: string
  enrollmentId: string
  score: number
  comments: string | null
  createdAt: string
  updatedAt: string
}
export type AcademicReport = {
  courseSectionId: string
  activeStudentCount: number
  studentsWithPublishedGrades: number
  studentsPendingGrades: number
  classAverage: number | null
  highestResult: number | null
  lowestResult: number | null
}
export type EvaluationInput = {
  courseSectionId: string
  name: string
  description: string | null
  maxScore: number
  weight: number
  evaluationDate: string
}
export type GradeInput = { evaluationId: string; enrollmentId: string; score: number; comments: string | null }

export const getEvaluations = (sectionId: string) =>
  apiRequest<Evaluation[]>(`/evaluations/course-section/${sectionId}`)
export const createEvaluation = (input: EvaluationInput) =>
  apiRequest<Evaluation>('/evaluations', { method: 'POST', body: JSON.stringify(input) })
export const updateEvaluation = (id: string, input: Omit<EvaluationInput, 'courseSectionId'> & { courseSectionId: string }) =>
  apiRequest<Evaluation>(`/evaluations/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateEvaluation = (id: string) =>
  apiRequest<void>(`/evaluations/${id}`, { method: 'DELETE' })
export const publishEvaluation = (id: string) =>
  apiRequest<Evaluation>(`/evaluations/${id}/publish`, { method: 'POST' })
export const getEvaluationGrades = (evaluationId: string) =>
  apiRequest<Grade[]>(`/grades/evaluation/${evaluationId}`)
export const createGrade = (input: GradeInput) =>
  apiRequest<Grade>('/grades', { method: 'POST', body: JSON.stringify(input) })
export const updateGrade = (id: string, input: { score: number; comments: string | null }) =>
  apiRequest<Grade>(`/grades/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const getSectionAcademicReport = (sectionId: string) =>
  apiRequest<AcademicReport>(`/grades/reports/course-section/${sectionId}`)
export const getSectionEnrollmentsForGrades = (sectionId: string) =>
  apiRequest<Enrollment[]>(`/enrollments?courseSectionId=${sectionId}`)
export const searchGradeRecords = (evaluationId: string) =>
  apiRequest<PagedResult<Grade>>(`/grades/search?evaluationId=${evaluationId}&pageNumber=1&pageSize=100`)
