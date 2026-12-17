import { afterEach, describe, expect, it, vi } from 'vitest'
import { apiRequest } from '../../services/api'
import type { Student } from '../students/students-api'
import { getEnrollmentStudents } from './enrollments-api'

vi.mock('../../services/api', () => ({ apiRequest: vi.fn() }))

const apiRequestMock = vi.mocked(apiRequest)
const page = (start: number, count: number) => ({
  items: Array.from({ length: count }, (_, index) => ({ id: `student-${start + index}` }) as Student),
  pageNumber: Math.floor((start - 1) / 100) + 1,
  pageSize: 100,
  totalCount: 201,
})

afterEach(() => vi.clearAllMocks())

describe('getEnrollmentStudents', () => {
  it('retrieves every page so enrolled students beyond the first 100 remain available', async () => {
    apiRequestMock
      .mockResolvedValueOnce(page(1, 100) as never)
      .mockResolvedValueOnce(page(101, 100) as never)
      .mockResolvedValueOnce(page(201, 1) as never)

    const students = await getEnrollmentStudents(' Ana ')

    expect(students).toHaveLength(201)
    expect(students[0].id).toBe('student-1')
    expect(students[100].id).toBe('student-101')
    expect(students[200].id).toBe('student-201')
    expect(apiRequestMock).toHaveBeenCalledTimes(3)
    expect(apiRequestMock).toHaveBeenNthCalledWith(1, '/students/search?pageNumber=1&pageSize=100&search=Ana')
    expect(apiRequestMock).toHaveBeenNthCalledWith(2, '/students/search?pageNumber=2&pageSize=100&search=Ana')
    expect(apiRequestMock).toHaveBeenNthCalledWith(3, '/students/search?pageNumber=3&pageSize=100&search=Ana')
  })
})
