import { apiRequest } from '../../services/api'
import type { Student, PagedResult } from '../students/students-api'
import type { CourseSection } from '../academics/course-sections-api'

export type Enrollment = { id: string; studentId: string; courseSectionId: string | null; enrolledAt: string; status: number; createdAt: string }
export type EnrollmentHistory = { id: string; enrollmentId: string; action: string; notes: string | null; occurredAt: string }

export const getEnrollmentStudents = (search: string) => {
  const params = new URLSearchParams({ pageNumber: '1', pageSize: '100' })
  if (search.trim()) params.set('search', search.trim())
  return apiRequest<PagedResult<Student>>('/students/search?' + params.toString())
}
export const getEnrollmentSections = () => apiRequest<CourseSection[]>('/course-sections')
export const getEnrollments = () => apiRequest<Enrollment[]>('/enrollments')
export const createEnrollment = (studentId: string, courseSectionId: string) =>
  apiRequest<Enrollment>('/enrollments', { method: 'POST', body: JSON.stringify({ studentId, courseSectionId }) })
export const cancelEnrollment = (id: string) => apiRequest<void>('/enrollments/' + id, { method: 'DELETE' })
export const getEnrollmentHistory = (id: string) => apiRequest<EnrollmentHistory[]>('/enrollments/' + id + '/history')
