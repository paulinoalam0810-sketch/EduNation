import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { TestAuthProvider } from '../../test-utils'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { InstitutionAcademicSettingsPage } from './InstitutionAcademicSettingsPage'
import { getCampuses, getInstitutionLevels, getInstitutionSubjectsAdmin, getStandardLevels, getSubjectCatalog } from './institution-academics-api'

vi.mock('./institution-academics-api', () => ({
  getCampuses: vi.fn(), getInstitutionLevels: vi.fn(), getInstitutionSubjectsAdmin: vi.fn(),
  getStandardLevels: vi.fn(), getSubjectCatalog: vi.fn(), getEducationGrades: vi.fn(),
  createCampus: vi.fn(), updateCampus: vi.fn(), deactivateCampus: vi.fn(),
  createInstitutionLevel: vi.fn(), renameInstitutionLevel: vi.fn(), setInstitutionLevelEnabled: vi.fn(),
  createEducationGrade: vi.fn(), updateEducationGrade: vi.fn(), deactivateEducationGrade: vi.fn(),
  enableInstitutionSubject: vi.fn(), renameInstitutionSubject: vi.fn(), setInstitutionSubjectEnabled: vi.fn(), requestNewSubject: vi.fn(),
}))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(<TestAuthProvider><MemoryRouter><QueryClientProvider client={client}><InstitutionAcademicSettingsPage /></QueryClientProvider></MemoryRouter></TestAuthProvider>)
}

describe('InstitutionAcademicSettingsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    vi.mocked(getCampuses).mockResolvedValue([])
    vi.mocked(getInstitutionLevels).mockResolvedValue([])
    vi.mocked(getStandardLevels).mockResolvedValue([{ id: 'standard-1', code: 'PRIMARY', defaultName: 'Primaria', sortOrder: 2, isStandard: true }])
    vi.mocked(getSubjectCatalog).mockResolvedValue([{ id: 'subject-1', code: 'MATH', name: 'Matemáticas', description: null, isActive: true }])
    vi.mocked(getInstitutionSubjectsAdmin).mockResolvedValue([])
  })

  it('shows campus administration by default', async () => {
    renderPage()
    expect(await screen.findByText('No hay campus registrados')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Registrar campus' })).toBeInTheDocument()
  })

  it('offers standard and custom education levels', async () => {
    renderPage()
    await screen.findByText('No hay campus registrados')
    fireEvent.click(screen.getByRole('tab', { name: 'Niveles y grados' }))
    expect(screen.getByRole('option', { name: 'Primaria' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Nivel personalizado' })).toBeInTheDocument()
  })

  it('shows the global subject catalog separately from institution subjects', async () => {
    renderPage()
    await screen.findByText('No hay campus registrados')
    fireEvent.click(screen.getByRole('tab', { name: 'Asignaturas' }))
    expect(screen.getByText('Catálogo global de asignaturas')).toBeInTheDocument()
    expect(screen.getByText('Matemáticas')).toBeInTheDocument()
    expect(screen.getByText('Asignaturas institucionales')).toBeInTheDocument()
  })
})
