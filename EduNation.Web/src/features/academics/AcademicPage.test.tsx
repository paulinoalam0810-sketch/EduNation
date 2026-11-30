import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { TestAuthProvider } from '../../test-utils'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AcademicPage } from './AcademicPage'
import { getAcademicPeriods, getCourses } from './academics-api'

vi.mock('./academics-api', () => ({
  getAcademicPeriods: vi.fn(),
  createAcademicPeriod: vi.fn(),
  updateAcademicPeriod: vi.fn(),
  deactivateAcademicPeriod: vi.fn(),
  getCourses: vi.fn(),
  createCourse: vi.fn(),
  updateCourse: vi.fn(),
  deactivateCourse: vi.fn(),
}))

function renderAcademicPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<TestAuthProvider><MemoryRouter><QueryClientProvider client={client}><AcademicPage /></QueryClientProvider></MemoryRouter></TestAuthProvider>)
}

describe('AcademicPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getAcademicPeriods).mockResolvedValue([{
      id: 'period-1',
      name: 'Año escolar 2026-2027',
      code: '2026-2027',
      startDate: '2026-08-01',
      endDate: '2027-06-30',
      createdAt: '2026-11-28T12:00:00Z',
      isActive: true,
    }])
    vi.mocked(getCourses).mockResolvedValue([{
      id: 'course-1',
      code: 'MAT-01',
      name: 'Matemáticas',
      description: 'Matemática general',
      credits: 4,
      createdAt: '2026-11-28T12:00:00Z',
      isActive: true,
    }])
  })

  it('loads academic periods from the API', async () => {
    renderAcademicPage()
    expect(await screen.findByText('Año escolar 2026-2027')).toBeInTheDocument()
    expect(screen.getByText('2026-2027')).toBeInTheDocument()
  })

  it('switches to the course catalog', async () => {
    renderAcademicPage()
    fireEvent.click(screen.getByRole('tab', { name: 'Asignaturas' }))
    expect(await screen.findByText('Matemáticas')).toBeInTheDocument()
    expect(screen.getByText('MAT-01')).toBeInTheDocument()
  })

  it('opens the academic period form', async () => {
    renderAcademicPage()
    await screen.findByText('Año escolar 2026-2027')
    fireEvent.click(screen.getByRole('button', { name: 'Nuevo período' }))
    expect(screen.getByRole('heading', { name: 'Registrar período académico' })).toBeInTheDocument()
    expect(screen.getByLabelText('Código')).toBeInTheDocument()
  })

  it('opens the course form from the catalog tab', async () => {
    renderAcademicPage()
    fireEvent.click(screen.getByRole('tab', { name: 'Asignaturas' }))
    await screen.findByText('Matemáticas')
    fireEvent.click(screen.getByRole('button', { name: 'Nueva asignatura' }))
    expect(screen.getByRole('heading', { name: 'Registrar asignatura' })).toBeInTheDocument()
    expect(screen.getByLabelText('Créditos')).toBeInTheDocument()
  })
})
