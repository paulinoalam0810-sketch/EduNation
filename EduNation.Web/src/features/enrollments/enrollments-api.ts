import { apiRequest } from '../../services/api'
import type { Student, PagedResult } from '../students/students-api'
import type { CourseSection } from '../academics/course-sections-api'

export type Enrollment = { id: string; studentId: string; courseSectionId: string | null; enrolledAt: string; status: number; createdAt: string }
export type EnrollmentHistory = { id: string; enrollmentId: string; action: string; notes: string | null; occurredAt: string }

export const getEnrollmentStudents = async (search: string): Promise<Student[]> => {
  const pageSize = 100
  const getPage = (pageNumber: number) => {
    const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })
    if (search.trim()) params.set('search', search.trim())
    return apiRequest<PagedResult<Student>>('/students/search?' + params.toString())
  }

  const firstPage = await getPage(1)
  const totalPages = Math.ceil(firstPage.totalCount / pageSize)
  const students = [...firstPage.items]

  for (let firstPageNumber = 2; firstPageNumber <= totalPages; firstPageNumber += 5) {
    const pageNumbers = Array.from(
      { length: Math.min(5, totalPages - firstPageNumber + 1) },
      (_, index) => firstPageNumber + index,
    )
    const remainingPages = await Promise.all(pageNumbers.map(getPage))
    students.push(...remainingPages.flatMap(page => page.items))
  }

  return students
}
export const getEnrollmentSections = () => apiRequest<CourseSection[]>('/course-sections')
export const getEnrollments = () => apiRequest<Enrollment[]>('/enrollments')
export const createEnrollment = (studentId: string, courseSectionId: string) =>
  apiRequest<Enrollment>('/enrollments', { method: 'POST', body: JSON.stringify({ studentId, courseSectionId }) })
export const cancelEnrollment = (id: string) => apiRequest<void>('/enrollments/' + id, { method: 'DELETE' })
export const getEnrollmentHistory = (id: string) => apiRequest<EnrollmentHistory[]>('/enrollments/' + id + '/history')
