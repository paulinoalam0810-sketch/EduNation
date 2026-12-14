import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { FinancePage } from './FinancePage'

describe('FinancePage', () => {
  it('announces the financial module as coming soon without exposing financial operations', () => {
    render(<FinancePage />)
    expect(screen.getByRole('heading', { name: 'Finanzas' })).toBeInTheDocument()
    expect(screen.getByText('PRÓXIMAMENTE')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Módulo financiero' })).toBeInTheDocument()
    expect(screen.getByText(/reportes financieros y consolidación de movimientos/i)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /registrar pago/i })).not.toBeInTheDocument()
  })
})
