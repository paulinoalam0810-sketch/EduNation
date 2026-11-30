import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from '../../app/auth-context'
import { FinancePage } from './FinancePage'

afterEach(() => vi.unstubAllGlobals())

const adminAuth: AuthContextValue = {
  user: { id: 'finance-admin', email: 'admin@example.test', roles: ['InstitutionAdmin'], institutionId: 'institution-1', institutionRole: 'Admin' },
  isLoading: false,
  signIn: vi.fn() as AuthContextValue['signIn'],
  completeLogin: vi.fn(),
  switchInstitution: vi.fn(),
  signOut: vi.fn(),
}

const statement = {
  studentId: 'student-1',
  currencyBalances: [{ currencyCode: 'DOP', totalCharges: 1500, totalAdjustments: 0, totalPaid: 0, outstandingBalance: 1500 }],
  charges: [{
    id: 'charge-1', studentId: 'student-1', feeConceptId: 'fee-1', feeConceptName: 'Mensualidad',
    description: 'Mensualidad de noviembre', currencyCode: 'DOP', amount: 1500,
    adjustedAmount: 0, paidAmount: 0, balance: 1500, dueDate: '2026-11-30', status: 0,
  }],
  payments: [],
}

function stubFinanceApi() {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = String(input)
    if (url.includes('/finance/settings')) {
      return new Response(JSON.stringify({ currencyCode: 'DOP', updatedAt: '2026-11-29T12:00:00Z' }), { status: 200 })
    }
    if (url.includes('/finance/fee-concepts')) {
      return new Response(JSON.stringify([{
        id: 'fee-1', code: 'MENSUALIDAD', name: 'Mensualidad', currencyCode: 'DOP',
        category: 0, defaultAmount: 1500, description: null, isActive: true,
      }]), { status: 200 })
    }
    if (url.includes('/students/search')) {
      return new Response(JSON.stringify({
        items: [{ id: 'student-1', firstName: 'Ana', lastName: 'Pérez', email: 'ana@example.test', dateOfBirth: '2010-01-01', createdAt: '2026-01-01', isActive: true }],
        pageNumber: 1, pageSize: 100, totalCount: 1,
      }), { status: 200 })
    }
    if (url.includes('/finance/students/student-1/statement')) {
      return new Response(JSON.stringify(statement), { status: 200 })
    }
    if (url.includes('/finance/payments') && init?.method === 'POST') {
      return new Response(JSON.stringify({
        id: 'payment-1', receiptNumber: 'REC-20261130-ABC123456789', studentId: 'student-1',
        paymentDate: '2026-11-30', amount: 500, currencyCode: 'DOP', method: 0,
        reference: null, notes: null,
        allocations: [{ chargeId: 'charge-1', chargeDescription: 'Mensualidad de noviembre', amount: 500 }],
      }), { status: 201, headers: { 'Content-Type': 'application/json' } })
    }
    return new Response(null, { status: 404 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function renderFinancePage() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={queryClient}>
      <AuthContext.Provider value={adminAuth}>
        <MemoryRouter><FinancePage /></MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

describe('FinancePage', () => {
  it('loads institution currency, fee concepts and student statement', async () => {
    stubFinanceApi()
    renderFinancePage()

    fireEvent.change(await screen.findByLabelText('Estudiante'), { target: { value: 'student-1' } })
    expect(await screen.findAllByText('Mensualidad de noviembre')).toHaveLength(2)
    expect(screen.getByText('Saldo pendiente · DOP')).toBeInTheDocument()
    expect(screen.getAllByText('Mensualidad').length).toBeGreaterThan(0)
    expect(screen.queryByRole('option', { name: /cheque|transferencia electrónica/i })).not.toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Efectivo' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Depósito bancario presencial' })).toBeInTheDocument()
  })

  it('records a partial payment and displays the immutable receipt', async () => {
    const fetchMock = stubFinanceApi()
    renderFinancePage()

    fireEvent.change(await screen.findByLabelText('Estudiante'), { target: { value: 'student-1' } })
    expect(await screen.findAllByText('Mensualidad de noviembre')).toHaveLength(2)
    fireEvent.change(screen.getByLabelText('Importe recibido'), { target: { value: '500' } })
    fireEvent.change(screen.getByLabelText('Fecha de pago'), { target: { value: '2026-11-30' } })
    fireEvent.click(screen.getByRole('button', { name: /registrar pago y emitir recibo/i }))

    expect(await screen.findByText(/REC-20261130-ABC123456789/)).toBeInTheDocument()
    const paymentRequest = fetchMock.mock.calls.find(([url, init]) =>
      String(url).includes('/finance/payments') && init?.method === 'POST')
    expect(paymentRequest).toBeDefined()
    expect(JSON.parse(String(paymentRequest?.[1]?.body))).toMatchObject({
      studentId: 'student-1', amount: 500, method: 0,
      allocations: [{ chargeId: 'charge-1', amount: 500 }],
    })
  })
})
