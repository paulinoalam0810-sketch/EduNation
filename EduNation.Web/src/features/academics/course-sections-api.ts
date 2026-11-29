import { apiRequest } from '../../services/api'

export type CourseSection = {
  id: string
  courseId: string
  institutionSubjectId: string
  academicPeriodId: string
  teacherId: string | null
  code: string
  name: string | null
  capacity: number
  createdAt: string
  isActive: boolean
}

export type CourseSectionInput = {
  courseId: string
  institutionSubjectId: string
  academicPeriodId: string
  teacherId: string | null
  code: string
  name: string | null
  capacity: number
}

export type InstitutionSubjectOption = {
  id: string
  displayName: string
  isEnabled: boolean
}

export type CourseOption = { id: string; name: string; code: string; isActive: boolean }
export type PeriodOption = { id: string; name: string; code: string; isActive: boolean }
export type TeacherOption = { id: string; firstName: string; lastName: string; isActive: boolean }

export const getCourseSections = () => apiRequest<CourseSection[]>('/course-sections')
export const getInstitutionSubjects = () =>
  apiRequest<InstitutionSubjectOption[]>('/academic-administration/subjects')
export const getSectionCourses = () => apiRequest<CourseOption[]>('/courses')
export const getSectionPeriods = () => apiRequest<PeriodOption[]>('/academic-periods')
export const getSectionTeachers = () => apiRequest<TeacherOption[]>('/teachers')

export const createCourseSection = (input: CourseSectionInput) =>
  apiRequest<CourseSection>('/course-sections', { method: 'POST', body: JSON.stringify(input) })
export const updateCourseSection = (id: string, input: CourseSectionInput) =>
  apiRequest<CourseSection>(`/course-sections/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateCourseSection = (id: string) =>
  apiRequest<void>(`/course-sections/${id}`, { method: 'DELETE' })
