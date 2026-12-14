import { render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from '../../app/auth-context'
import { ReportsPage } from './ReportsPage'

const auth: AuthContextValue = {
  user: { id: 'owner-1', email: 'owner@example.test', roles: ['Owner'], institutionId: 'institution-1', institutionRole: 'Owner' },
  isLoading: false, signIn: vi.fn() as AuthContextValue['signIn'], completeLogin: vi.fn(),
  switchInstitution: vi.fn(), signOut: vi.fn(),
}
afterEach(() => vi.unstubAllGlobals())

describe('ReportsPage', () => {
  it('loads academic and attendance indicators for the selected period', async () => {
    vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input)
      if (url.endsWith('/academic-periods')) return new Response(JSON.stringify([{ id: 'period-1', name: '2026-2027', code: '26-27', startDate: '2026-08-01', endDate: '2027-06-30', isActive: true }]), { status: 200 })
      if (url.endsWith('/period-1/academic')) return new Response(JSON.stringify({ academicPeriodId: 'period-1', activeCourseSections: 4, activeEnrollments: 80, activeStudents: 72, enrollmentsWithPublishedGrades: 60, enrollmentsPendingGrades: 20, averageResult: 87.5, highestResult: 99, lowestResult: 61 }), { status: 200 })
      if (url.endsWith('/period-1/attendance')) return new Response(JSON.stringify({ academicPeriodId: 'period-1', activeCourseSections: 4, activeEnrollments: 80, totalAttendanceRecords: 400, present: 350, absent: 25, late: 15, excused: 10, attendanceRate: 93.2 }), { status: 200 })
      return new Response(null, { status: 404 })
    }))
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    render(<QueryClientProvider client={client}><AuthContext.Provider value={auth}><MemoryRouter><ReportsPage /></MemoryRouter></AuthContext.Provider></QueryClientProvider>)
    expect(await screen.findByText('87.5%')).toBeInTheDocument()
    expect(screen.getByText('93.2%')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /exportar pdf/i })).toBeEnabled()
    expect(screen.getByRole('button', { name: /exportar excel/i })).toBeEnabled()
  })
})
