import { apiRequest } from '../../services/api'

export type Teacher = {
  id: string
  firstName: string
  lastName: string
  email: string
  phoneNumber: string | null
  createdAt: string
  isActive: boolean
}

export type TeacherInput = {
  firstName: string
  lastName: string
  email: string
  phoneNumber: string | null
}

export type PagedTeachers = {
  items: Teacher[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export function getTeachers(search: string, pageNumber = 1, pageSize = 10) {
  const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })
  if (search.trim()) params.set('search', search.trim())
  return apiRequest<PagedTeachers>(`/teachers/search?${params.toString()}`)
}

export function createTeacher(input: TeacherInput) {
  return apiRequest<Teacher>('/teachers', { method: 'POST', body: JSON.stringify(input) })
}

export function updateTeacher(id: string, input: TeacherInput) {
  return apiRequest<Teacher>(`/teachers/${id}`, { method: 'PUT', body: JSON.stringify(input) })
}

export function deactivateTeacher(id: string) {
  return apiRequest<void>(`/teachers/${id}`, { method: 'DELETE' })
}
