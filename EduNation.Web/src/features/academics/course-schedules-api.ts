import { apiRequest } from '../../services/api'

export type CourseSchedule = {
  id: string
  courseSectionId: string
  courseName: string
  sectionCode: string
  sectionName: string | null
  academicPeriodId: string
  academicPeriodName: string
  teacherId: string | null
  teacherName: string | null
  campusId: string | null
  campusName: string | null
  dayOfWeek: number
  startTime: string
  endTime: string
  location: string | null
  deliveryMode: number
  isActive: boolean
}

export type CourseScheduleInput = {
  courseSectionId: string
  dayOfWeek: number
  startTime: string
  endTime: string
  campusId: string | null
  location: string | null
  deliveryMode: number
}

export const getCourseSchedules = () => apiRequest<CourseSchedule[]>('/course-schedules')
export const createCourseSchedule = (input: CourseScheduleInput) =>
  apiRequest<CourseSchedule>('/course-schedules', { method: 'POST', body: JSON.stringify(input) })
export const updateCourseSchedule = (id: string, input: CourseScheduleInput) =>
  apiRequest<CourseSchedule>(`/course-schedules/${id}`, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateCourseSchedule = (id: string) =>
  apiRequest<void>(`/course-schedules/${id}`, { method: 'DELETE' })
