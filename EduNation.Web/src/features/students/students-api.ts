import { apiRequest } from '../../services/api'

export type Student = {
  id: string
  firstName: string
  lastName: string
  email: string
  dateOfBirth: string
  createdAt: string
  isActive: boolean
}

export type PagedResult<T> = {
  items: T[]
  pageNumber: number
  pageSize: number
  totalCount: number
}

export type StudentInput = {
  firstName: string
  lastName: string
  email: string
  dateOfBirth: string
}

export function getStudents(search: string, pageNumber = 1, pageSize = 10) {
  const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })
  if (search.trim()) params.set('search', search.trim())
  return apiRequest<PagedResult<Student>>(`/students/search?${params.toString()}`)
}

export function createStudent(input: StudentInput) {
  return apiRequest<Student>('/students', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function updateStudent(id: string, input: StudentInput) {
  return apiRequest<Student>(`/students/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  })
}

export function deactivateStudent(id: string) {
  return apiRequest<void>(`/students/${id}`, { method: 'DELETE' })
}
