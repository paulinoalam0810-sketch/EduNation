import { apiRequest } from '../../services/api'

export type AcademicPeriod = {
  id: string
  name: string
  code: string
  startDate: string
  endDate: string
  createdAt: string
  isActive: boolean
}

export type AcademicPeriodInput = {
  name: string
  code: string
  startDate: string
  endDate: string
}

export type Course = {
  id: string
  code: string
  name: string
  description: string | null
  credits: number
  createdAt: string
  isActive: boolean
}

export type CourseInput = {
  code: string
  name: string
  description: string | null
  credits: number
}

export const getAcademicPeriods = () => apiRequest<AcademicPeriod[]>('/academic-periods')
export const createAcademicPeriod = (input: AcademicPeriodInput) =>
  apiRequest<AcademicPeriod>('/academic-periods', { method: 'POST', body: JSON.stringify(input) })
export const updateAcademicPeriod = (id: string, input: AcademicPeriodInput) =>
  apiRequest<AcademicPeriod>(`/academic-periods/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateAcademicPeriod = (id: string) =>
  apiRequest<void>(`/academic-periods/${id}`, { method: 'DELETE' })

export const getCourses = () => apiRequest<Course[]>('/courses')
export const createCourse = (input: CourseInput) =>
  apiRequest<Course>('/courses', { method: 'POST', body: JSON.stringify(input) })
export const updateCourse = (id: string, input: CourseInput) =>
  apiRequest<Course>(`/courses/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateCourse = (id: string) =>
  apiRequest<void>(`/courses/${id}`, { method: 'DELETE' })
