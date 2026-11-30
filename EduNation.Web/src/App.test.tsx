import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppProviders } from './app/providers'
import { AuthProvider } from './app/AuthProvider'
import { AuthContext, type AuthContextValue } from './app/auth-context'
import { LoginPage } from './features/auth/LoginPage'
import { DashboardPage } from './features/dashboard/DashboardPage'

afterEach(() => vi.unstubAllGlobals())

const dashboardAuth: AuthContextValue = {
  user: { id: 'admin-user', email: 'admin@example.test', roles: ['InstitutionAdmin'], institutionId: 'institution-1', institutionRole: 'Admin' },
  isLoading: false,
  signIn: vi.fn() as AuthContextValue['signIn'],
  completeLogin: vi.fn(),
  switchInstitution: vi.fn(),
  signOut: vi.fn(),
}

function stubDashboardApi() {
  vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL) => {
    const url = String(input)
    if (url.endsWith('/academic-periods')) {
      return new Response(JSON.stringify([{ id: 'period-1', name: '2026-2027', code: '26-27', startDate: '2026-09-01', endDate: '2027-06-30', isActive: true }]), { status: 200 })
    }
    if (url.endsWith('/academic')) {
      return new Response(JSON.stringify({
        academicPeriodId: 'period-1', activeCourseSections: 42, activeEnrollments: 1320,
        activeStudents: 1284, enrollmentsWithPublishedGrades: 1200, enrollmentsPendingGrades: 120,
        averageResult: 91.4, highestResult: 99.5, lowestResult: 62.0,
      }), { status: 200 })
    }
    if (url.endsWith('/attendance')) {
      return new Response(JSON.stringify({
        academicPeriodId: 'period-1', activeCourseSections: 42, activeEnrollments: 1320,
        totalAttendanceRecords: 1284, present: 1215, absent: 52, late: 17, excused: 8, attendanceRate: 94.6,
      }), { status: 200 })
    }
    return new Response(null, { status: 404 })
  }))
}

function renderDashboard(auth = dashboardAuth) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={queryClient}>
      <AuthContext.Provider value={auth}>
        <MemoryRouter><DashboardPage /></MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

describe('EduNation dashboard', () => {
  it('renders real institutional indicators from the active academic period', async () => {
    stubDashboardApi()
    renderDashboard()
    expect(screen.getByRole('heading', { name: /bienvenido a edunation/i })).toBeInTheDocument()
    expect(await screen.findByText('1,284')).toBeInTheDocument()
    expect(screen.getByText('42')).toBeInTheDocument()
    expect(screen.getAllByText('91.4%')).toHaveLength(2)
    expect(screen.getByText('94.6%')).toBeInTheDocument()
    expect(screen.getByText('Asistencia del período')).toBeInTheDocument()
    expect(screen.queryByText(/datos de demostración/i)).not.toBeInTheDocument()
    expect(screen.queryByText('Actividad reciente')).not.toBeInTheDocument()
  })

  it('links to the students module', () => {
    stubDashboardApi()
    renderDashboard()
    expect(screen.getByRole('link', { name: /gestionar estudiantes/i })).toHaveAttribute('href', '/students')
  })

  it('shows only the authenticated student academic portal', async () => {
    const studentAuth: AuthContextValue = {
      ...dashboardAuth,
      user: { id: 'student-user', email: 'student@example.test', roles: [], institutionId: 'institution-1', institutionRole: 'Student' },
    }
    vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input)
      if (url.endsWith('/my-academic/student/sections')) {
        return new Response(JSON.stringify([{ id: 'section-1', code: 'MAT-1', name: 'Sección A', course: 'Matemáticas', academicPeriodId: 'period-1' }]), { status: 200 })
      }
      if (url.endsWith('/results')) {
        return new Response(JSON.stringify({ weightedScore: 91.5, totalWeight: 40, gradesCount: 2, evaluations: [] }), { status: 200 })
      }
      if (url.endsWith('/attendance')) {
        return new Response(JSON.stringify({ totalRecords: 8, presentCount: 7, absentCount: 1, lateCount: 0, excusedCount: 0, attendanceRate: 87.5 }), { status: 200 })
      }
      if (url.endsWith('/my-finance/student/statement')) {
        return new Response(JSON.stringify({ studentId: 'student-user', currencyBalances: [], charges: [], payments: [] }), { status: 200 })
      }
      return new Response(null, { status: 404 })
    }))
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    render(<QueryClientProvider client={queryClient}><AuthContext.Provider value={studentAuth}><MemoryRouter><DashboardPage /></MemoryRouter></AuthContext.Provider></QueryClientProvider>)
    expect(await screen.findByRole('heading', { name: 'Mi espacio académico' })).toBeInTheDocument()
    expect(await screen.findByText('Matemáticas · Sección A')).toBeInTheDocument()
    expect(await screen.findByText('91.50%')).toBeInTheDocument()
    expect(screen.queryByText('Estudiantes activos')).not.toBeInTheDocument()
  })
})

describe('EduNation authentication routing', () => {
  it('redirects unauthenticated visitors to the login screen', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 401 })))
    render(<AppProviders />)
    expect(await screen.findByRole('heading', { name: 'Bienvenido de nuevo' })).toBeInTheDocument()
    expect(screen.getByLabelText('Correo electrónico')).toBeInTheDocument()
    expect(screen.getByLabelText('Contraseña')).toBeInTheDocument()
  })
})

describe('EduNation login form', () => {
  it('keeps invalid credentials on the credential step', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ error: 'Credenciales inválidas.' }), {
        status: 401,
        headers: { 'Content-Type': 'application/json' },
      }))
    vi.stubGlobal('fetch', fetchMock)

    render(<MemoryRouter><AuthProvider><LoginPage /></AuthProvider></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Bienvenido de nuevo' })).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Correo electrónico'), { target: { value: 'user@example.com' } })
    fireEvent.change(screen.getByLabelText('Contraseña'), { target: { value: 'WrongPassword123!' } })
    fireEvent.click(screen.getByRole('button', { name: /iniciar sesión/i }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Credenciales inválidas.')
    expect(screen.queryByLabelText('Código de autenticación')).not.toBeInTheDocument()
  })
})
