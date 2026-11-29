import { apiRequest } from '../../services/api'

export type AttendanceStatus = 0 | 1 | 2 | 3
export type AttendanceRecord = {
  id: string
  enrollmentId: string
  attendanceSessionId: string | null
  date: string
  status: AttendanceStatus
  createdAt: string
}
export type AttendanceSession = {
  id: string
  courseSectionId: string
  sessionDate: string
  startTime: string
  topic: string | null
  createdAt: string
}
export type AttendanceSummary = {
  courseSectionId: string
  activeEnrollmentCount: number
  totalRecords: number
  presentCount: number
  absentCount: number
  lateCount: number
  excusedCount: number
  attendanceRate: number | null
}

export const getSectionAttendance = (sectionId: string, date: string) =>
  apiRequest<AttendanceRecord[]>(`/attendances/course-section/${sectionId}/date/${date}`)
export const getAttendanceSessions = (sectionId: string, date: string) =>
  apiRequest<AttendanceSession[]>(`/attendance-sessions/section/${sectionId}/date/${date}`)
export const getSectionEnrollments = (sectionId: string) =>
  apiRequest<import('../enrollments/enrollments-api').Enrollment[]>(`/enrollments?courseSectionId=${sectionId}`)
export const createAttendanceSession = (input: { courseSectionId: string; sessionDate: string; startTime: string; topic: string | null }) =>
  apiRequest<AttendanceSession>('/attendance-sessions', { method: 'POST', body: JSON.stringify(input) })
export const createAttendance = (input: { enrollmentId: string; attendanceSessionId: string; date: string; status: AttendanceStatus }) =>
  apiRequest<AttendanceRecord>('/attendances', { method: 'POST', body: JSON.stringify(input) })
export const updateAttendance = (id: string, status: AttendanceStatus) =>
  apiRequest<AttendanceRecord>(`/attendances/${id}`, { method: 'PUT', body: JSON.stringify(status) })
export const getSectionAttendanceSummary = (sectionId: string) =>
  apiRequest<AttendanceSummary>(`/attendances/summary/course-section/${sectionId}`)
