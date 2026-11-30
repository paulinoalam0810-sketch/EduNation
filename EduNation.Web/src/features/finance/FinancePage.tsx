import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AlertCircle, Banknote, Receipt, Wallet, Plus } from 'lucide-react'
import { apiRequest } from '../../services/api'
import { getStudents } from '../students/students-api'
import { useAuth } from '../../app/auth-context'

type FinanceSettings = { currencyCode: string; updatedAt: string }
type FeeConcept = { id: string; code: string; name: string; currencyCode: string; category: number; defaultAmount: number | null; description: string | null; isActive: boolean }
type Charge = { id: string; studentId: string; feeConceptId: string; feeConceptName: string; description: string; currencyCode: string; amount: number; adjustedAmount: number; paidAmount: number; balance: number; dueDate: string; status: number }
type Payment = { id: string; receiptNumber: string; paymentDate: string; amount: number; currencyCode: string; method: number; reference: string | null; allocations: { chargeId: string; chargeDescription: string; amount: number }[] }
type Statement = { studentId: string; currencyBalances: { currencyCode: string; totalCharges: number; totalAdjustments: number; totalPaid: number; outstandingBalance: number }[]; charges: Charge[]; payments: Payment[] }

const categories = ['Mensualidad', 'Inscripción', 'Materiales', 'Transporte', 'Otros']
const adjustmentTypes = ['Descuento', 'Beca', 'Exoneración']

function money(amount: number, currency: string) {
  try {
    return new Intl.NumberFormat('es-DO', { style: 'currency', currency }).format(amount)
  } catch {
    return `${amount.toFixed(2)} ${currency}`
  }
}

function chargeStatus(status: number) {
  return ['Pendiente', 'Pago parcial', 'Pagado', 'Exonerado'][status] ?? 'Desconocido'
}

export function FinancePage() {
  const { user } = useAuth()
  return <FinancePageContent key={user?.institutionId ?? 'no-active-institution'} />
}

function FinancePageContent() {
  const { user } = useAuth()
  const activeInstitutionId = user?.institutionId ?? ''
  const activeRole = user?.institutionRole ?? user?.roles.find(role => ['Owner', 'Admin', 'Coordinator'].includes(role))
  const canManageFinancialSettings = activeRole === 'Owner' || activeRole === 'Admin' || user?.roles.includes('InstitutionAdmin')
  const canApproveAdjustments = activeRole === 'Owner' || activeRole === 'Admin' || user?.roles.includes('InstitutionAdmin')
  const queryClient = useQueryClient()
  const [currencyCode, setCurrencyCode] = useState('')
  const [studentId, setStudentId] = useState('')
  const [studentSearch, setStudentSearch] = useState('')
  const [feeCode, setFeeCode] = useState('')
  const [feeName, setFeeName] = useState('')
  const [feeCategory, setFeeCategory] = useState('0')
  const [feeAmount, setFeeAmount] = useState('')
  const [feeDescription, setFeeDescription] = useState('')
  const [chargeConceptId, setChargeConceptId] = useState('')
  const [chargeAmount, setChargeAmount] = useState('')
  const [chargeDescription, setChargeDescription] = useState('')
  const [dueDate, setDueDate] = useState('')
  const [selectedChargeId, setSelectedChargeId] = useState('')
  const [paymentAmount, setPaymentAmount] = useState('')
  const [paymentDate, setPaymentDate] = useState('')
  const [paymentMethod, setPaymentMethod] = useState('0')
  const [paymentReference, setPaymentReference] = useState('')
  const [adjustmentType, setAdjustmentType] = useState('0')
  const [adjustmentAmount, setAdjustmentAmount] = useState('')
  const [adjustmentReason, setAdjustmentReason] = useState('')
  const [lastReceipt, setLastReceipt] = useState<Payment | null>(null)

  const settingsQuery = useQuery({
    queryKey: ['finance', 'settings', activeInstitutionId],
    queryFn: () => apiRequest<FinanceSettings | null>('/finance/settings'),
  })
  const conceptsQuery = useQuery({
    queryKey: ['finance', 'fee-concepts', activeInstitutionId],
    queryFn: () => apiRequest<FeeConcept[]>('/finance/fee-concepts'),
  })
  const studentsQuery = useQuery({
    queryKey: ['finance', 'students', activeInstitutionId, studentSearch],
    queryFn: () => getStudents(studentSearch, 1, 100),
  })
  const statementQuery = useQuery({
    queryKey: ['finance', 'statement', activeInstitutionId, studentId],
    queryFn: () => apiRequest<Statement>(`/finance/students/${studentId}/statement`),
    enabled: !!studentId,
  })

  const statement = statementQuery.data
  const concepts = conceptsQuery.data ?? []
  const openCharges = useMemo(
    () => (statement?.charges ?? []).filter(charge => charge.balance > 0),
    [statement?.charges],
  )
  const effectiveSelectedChargeId = selectedChargeId || openCharges[0]?.id || ''
  const selectedCharge = statement?.charges.find(charge => charge.id === effectiveSelectedChargeId) ?? null

  const updateSettingsMutation = useMutation({
    mutationFn: (input: { currencyCode: string }) => apiRequest<FinanceSettings>('/finance/settings', { method: 'PUT', body: JSON.stringify(input) }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['finance', 'settings', activeInstitutionId] }),
  })
  const createConceptMutation = useMutation({
    mutationFn: (input: object) => apiRequest<FeeConcept>('/finance/fee-concepts', { method: 'POST', body: JSON.stringify(input) }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['finance', 'fee-concepts', activeInstitutionId] })
      setFeeCode(''); setFeeName(''); setFeeAmount(''); setFeeDescription('')
    },
  })
  const createChargeMutation = useMutation({
    mutationFn: (input: object) => apiRequest<Charge>('/finance/charges', { method: 'POST', body: JSON.stringify(input) }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['finance', 'statement', activeInstitutionId, studentId] })
      setChargeAmount(''); setChargeDescription(''); setDueDate('')
    },
  })
  const adjustmentMutation = useMutation({
    mutationFn: (input: object) => apiRequest<void>(`/finance/charges/${effectiveSelectedChargeId}/adjustments`, { method: 'POST', body: JSON.stringify(input) }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['finance', 'statement', activeInstitutionId, studentId] })
      setAdjustmentAmount(''); setAdjustmentReason('')
    },
  })
  const paymentMutation = useMutation({
    mutationFn: (input: object) => apiRequest<Payment>('/finance/payments', { method: 'POST', body: JSON.stringify(input) }),
    onSuccess: async receipt => {
      setLastReceipt(receipt)
      setSelectedChargeId('')
      await queryClient.invalidateQueries({ queryKey: ['finance', 'statement', activeInstitutionId, studentId] })
      setPaymentAmount(''); setPaymentReference('')
    },
  })

  const currency = settingsQuery.data?.currencyCode ?? ''
  const selectedStudent = studentsQuery.data?.items.find(student => student.id === studentId)

  function mutationError(...errors: (Error | null | undefined)[]) {
    const error = errors.find(Boolean)
    return error ? <p className="students-error" role="alert"><AlertCircle size={15} />{error.message}</p> : null
  }

  return (
    <div className="students-page finance-page">
      <section className="students-heading">
        <div><p className="eyebrow">ADMINISTRACIÓN INSTITUCIONAL</p><h1>Finanzas</h1><p className="students-subtitle">Cargos, pagos presenciales, ajustes y estados de cuenta.</p></div>
        <div className="finance-currency-chip"><Wallet size={16} />{currency || 'Moneda sin configurar'}</div>
      </section>

      <section className="students-form-panel finance-settings-panel">
        <div className="students-form-heading"><div><h2>Configuración financiera</h2><p>La moneda se guarda por institución. Los cargos y pagos históricos conservan su moneda original.</p></div></div>
        {canManageFinancialSettings ? <form className="finance-inline-form" onSubmit={event => { event.preventDefault(); updateSettingsMutation.mutate({ currencyCode: currencyCode || currency }) }}>
          <label>Moneda principal (código ISO 4217)<input required minLength={3} maxLength={3} value={currencyCode || currency} onChange={event => setCurrencyCode(event.target.value.toUpperCase())} placeholder="DOP" /></label>
          <button className="primary-button" type="submit" disabled={updateSettingsMutation.isPending || !(currencyCode || currency)}>{updateSettingsMutation.isPending ? 'Guardando…' : 'Guardar moneda'}</button>
        </form> : <p className="finance-hint">Moneda configurada: {currency || 'Pendiente de configuración por un administrador institucional'}.</p>}
        {mutationError(updateSettingsMutation.error, settingsQuery.error)}
        {!currency && <p className="finance-hint">Configura la moneda principal para habilitar los conceptos de cobro y los cargos.</p>}
      </section>

      {currency && <>
        <section className="students-form-panel">
          <div className="students-form-heading"><div><h2>Conceptos de cobro</h2><p>Define las cuotas y servicios que la institución puede cobrar.</p></div></div>
          <form className="finance-form-grid" onSubmit={event => {
            event.preventDefault()
            createConceptMutation.mutate({ code: feeCode, name: feeName, category: Number(feeCategory), defaultAmount: feeAmount ? Number(feeAmount) : null, description: feeDescription || null })
          }}>
            <label>Código<input required maxLength={32} value={feeCode} onChange={event => setFeeCode(event.target.value.toUpperCase())} placeholder="MENSUALIDAD" /></label>
            <label>Nombre<input required maxLength={120} value={feeName} onChange={event => setFeeName(event.target.value)} placeholder="Mensualidad" /></label>
            <label>Categoría<select value={feeCategory} onChange={event => setFeeCategory(event.target.value)}>{categories.map((category, index) => <option key={category} value={index}>{category}</option>)}</select></label>
            <label>Importe predeterminado<input type="number" min="0.01" step="0.01" value={feeAmount} onChange={event => setFeeAmount(event.target.value)} placeholder="Opcional" /></label>
            <label className="finance-wide-field">Descripción<input maxLength={500} value={feeDescription} onChange={event => setFeeDescription(event.target.value)} placeholder="Descripción del concepto" /></label>
            <button className="primary-button" type="submit" disabled={createConceptMutation.isPending}><Plus size={15} />Crear concepto</button>
          </form>
          {mutationError(createConceptMutation.error, conceptsQuery.error)}
          <div className="finance-concept-list">{concepts.map(concept => <div className="finance-concept-row" key={concept.id}><div><strong>{concept.name}</strong><small>{concept.code} · {categories[concept.category] ?? 'Otro'} · {concept.currencyCode}</small></div><strong>{concept.defaultAmount == null ? 'Importe libre' : money(concept.defaultAmount, concept.currencyCode)}</strong></div>)}{conceptsQuery.isPending && <p className="students-state">Cargando conceptos…</p>}{!conceptsQuery.isPending && !concepts.length && <p className="students-state">Todavía no hay conceptos de cobro.</p>}</div>
        </section>

        <section className="students-form-panel">
          <div className="students-form-heading"><div><h2>Cuenta del estudiante</h2><p>Selecciona un expediente para consultar cargos, pagos y saldo.</p></div></div>
          <label className="finance-student-select">Buscar estudiante<input value={studentSearch} onChange={event => { setStudentSearch(event.target.value); setStudentId(''); setSelectedChargeId(''); setLastReceipt(null) }} placeholder="Nombre o correo electrónico" /></label>
          <label className="finance-student-select">Estudiante<select value={studentId} onChange={event => { setStudentId(event.target.value); setSelectedChargeId(''); setLastReceipt(null) }}><option value="">Selecciona un estudiante</option>{(studentsQuery.data?.items ?? []).map(student => <option key={student.id} value={student.id}>{student.firstName} {student.lastName} · {student.email}</option>)}</select></label>
          {studentsQuery.isPending && <p className="students-state">Cargando estudiantes…</p>}
          {mutationError(studentsQuery.error)}
          {selectedStudent && <p className="finance-hint">Cuenta de {selectedStudent.firstName} {selectedStudent.lastName}</p>}
          {statementQuery.isPending && <p className="students-state">Cargando estado de cuenta…</p>}
          {mutationError(statementQuery.error)}
          {statement && <>
            <div className="finance-balance-grid">{statement.currencyBalances.map(balance => <article key={balance.currencyCode}><span>Saldo pendiente · {balance.currencyCode}</span><strong>{money(balance.outstandingBalance, balance.currencyCode)}</strong><small>Cargos {money(balance.totalCharges, balance.currencyCode)} · Ajustes {money(balance.totalAdjustments, balance.currencyCode)} · Pagado {money(balance.totalPaid, balance.currencyCode)}</small></article>)}</div>
            <div className="finance-charge-list"><div className="finance-section-title"><h3>Cargos</h3><span>{statement.charges.length} registros</span></div>{statement.charges.map(charge => <button type="button" className={'finance-charge-row' + (effectiveSelectedChargeId === charge.id ? ' selected' : '')} key={charge.id} onClick={() => setSelectedChargeId(charge.id)}><div><strong>{charge.description}</strong><small>{charge.feeConceptName} · Vence {charge.dueDate.split('-').reverse().join('/')}</small></div><div><strong>{money(charge.balance, charge.currencyCode)}</strong><small>{chargeStatus(charge.status)}</small></div></button>)}{!statement.charges.length && <p className="students-state">Este estudiante no tiene cargos registrados.</p>}</div>
          </>}
        </section>

        {studentId && <>
          <section className="finance-actions-grid">
            <article className="students-form-panel">
              <div className="students-form-heading"><div><h2>Crear cargo</h2><p>Registra una cuota o servicio para el estudiante seleccionado.</p></div></div>
              <form className="finance-action-form" onSubmit={event => {
                event.preventDefault()
                createChargeMutation.mutate({ studentId, feeConceptId: chargeConceptId, academicPeriodId: null, description: chargeDescription || null, amount: chargeAmount ? Number(chargeAmount) : null, dueDate })
              }}>
                <label>Concepto<select required value={chargeConceptId} onChange={event => setChargeConceptId(event.target.value)}><option value="">Selecciona concepto</option>{concepts.filter(item => item.isActive && item.currencyCode === currency).map(item => <option key={item.id} value={item.id}>{item.name}{item.defaultAmount == null ? '' : ` · ${money(item.defaultAmount, item.currencyCode)}`}</option>)}</select></label>
                <label>Importe<input type="number" min="0.01" step="0.01" value={chargeAmount} onChange={event => setChargeAmount(event.target.value)} placeholder="Usar importe predeterminado" /></label>
                <label>Descripción (opcional)<input maxLength={250} value={chargeDescription} onChange={event => setChargeDescription(event.target.value)} /></label>
                <label>Fecha límite<input required type="date" value={dueDate} onChange={event => setDueDate(event.target.value)} /></label>
                <button className="primary-button" type="submit" disabled={createChargeMutation.isPending || !chargeConceptId || !dueDate}>Crear cargo</button>
              </form>
              {mutationError(createChargeMutation.error)}
            </article>

            <article className="students-form-panel">
              <div className="students-form-heading"><div><h2>Registrar pago</h2><p>Se emite un recibo al completar el registro. No se permiten anulaciones ni reembolsos.</p></div><Receipt size={20} /></div>
              {selectedCharge && selectedCharge.balance > 0 ? <form className="finance-action-form" onSubmit={event => {
                event.preventDefault()
                paymentMutation.mutate({ studentId, paymentDate, amount: Number(paymentAmount), method: Number(paymentMethod), allocations: [{ chargeId: selectedCharge.id, amount: Number(paymentAmount) }], reference: paymentReference || null, notes: null })
              }}>
                <div className="finance-selected-charge"><span>{selectedCharge.description}</span><strong>Saldo: {money(selectedCharge.balance, selectedCharge.currencyCode)}</strong></div>
                <label>Importe recibido<input required type="number" min="0.01" max={selectedCharge.balance} step="0.01" value={paymentAmount} onChange={event => setPaymentAmount(event.target.value)} /></label>
                <label>Fecha de pago<input required type="date" value={paymentDate} onChange={event => setPaymentDate(event.target.value)} /></label>
                <label>Método<select value={paymentMethod} onChange={event => setPaymentMethod(event.target.value)}><option value="0">Efectivo</option><option value="1">Depósito bancario presencial</option></select></label>
                <label>Referencia del depósito (opcional)<input maxLength={80} value={paymentReference} onChange={event => setPaymentReference(event.target.value)} /></label>
                <button className="primary-button" type="submit" disabled={paymentMutation.isPending || !paymentAmount || !paymentDate || Number(paymentAmount) > selectedCharge.balance}><Banknote size={16} />{paymentMutation.isPending ? 'Registrando…' : 'Registrar pago y emitir recibo'}</button>
              </form> : <p className="students-state">Selecciona un cargo con saldo pendiente para registrar un pago.</p>}
              {mutationError(paymentMutation.error)}
              {lastReceipt && <div className="finance-receipt"><div><Receipt size={17} /><strong>Recibo {lastReceipt.receiptNumber}</strong></div><strong>{money(lastReceipt.amount, lastReceipt.currencyCode)}</strong><small>Pago registrado correctamente. El recibo permanece en el historial.</small></div>}
            </article>
          </section>

          {canApproveAdjustments && selectedCharge && selectedCharge.balance > 0 && <section className="students-form-panel">
            <div className="students-form-heading"><div><h2>Aplicar descuento, beca o exoneración</h2><p>El ajuste requiere motivo y autorización. No puede superar el saldo pendiente.</p></div></div>
            <form className="finance-inline-form" onSubmit={event => {
              event.preventDefault()
              adjustmentMutation.mutate({ type: Number(adjustmentType), amount: Number(adjustmentAmount), reason: adjustmentReason })
            }}>
              <label>Tipo<select value={adjustmentType} onChange={event => setAdjustmentType(event.target.value)}>{adjustmentTypes.map((type, index) => <option key={type} value={index}>{type}</option>)}</select></label>
              <label>Importe<input required type="number" min="0.01" max={selectedCharge.balance} step="0.01" value={adjustmentAmount} onChange={event => setAdjustmentAmount(event.target.value)} /></label>
              <label>Motivo<input required maxLength={300} value={adjustmentReason} onChange={event => setAdjustmentReason(event.target.value)} /></label>
              <button className="primary-button" type="submit" disabled={adjustmentMutation.isPending || !adjustmentAmount || !adjustmentReason.trim()}>Aplicar ajuste</button>
            </form>
            {mutationError(adjustmentMutation.error)}
          </section>}
        </>}

        {statement && <section className="students-form-panel">
          <div className="students-form-heading"><div><h2>Historial de pagos</h2><p>Los recibos registrados se conservan como registros inmutables.</p></div></div>
          <div className="finance-payment-list">{statement.payments.map(payment => <article key={payment.id}><div><strong>{payment.receiptNumber}</strong><small>{payment.paymentDate.split('-').reverse().join('/')} · {payment.method === 0 ? 'Efectivo' : 'Depósito bancario presencial'}</small><span>{payment.allocations.map(item => item.chargeDescription).join(', ')}</span></div><strong>{money(payment.amount, payment.currencyCode)}</strong></article>)}{!statement.payments.length && <p className="students-state">No hay pagos registrados para este estudiante.</p>}</div>
        </section>}
      </>}
    </div>
  )
}
