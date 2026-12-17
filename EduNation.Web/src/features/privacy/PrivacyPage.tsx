import { useCallback, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Download, ShieldCheck } from 'lucide-react'
import { useAuth } from '../../app/auth-context'
import { apiDownload, apiRequest } from '../../services/api'

type PrivacyRequest = { id: string; requesterUserId?: string; type: 'DataAccess' | 'Erasure'; status: 'Pending' | 'InReview' | 'Approved' | 'Rejected' | 'Fulfilled' | 'Cancelled'; description?: string | null; requestedAt: string; resolutionNote?: string | null }
type RetentionPolicy = { academicRecordsRetentionYears: number | null; financialRecordsRetentionYears: number | null; documentRetentionYears: number | null; inactiveAccountRetentionDays: number | null; policyNotes: string | null }
type RetentionField = keyof RetentionPolicy
const statusLabels: Record<PrivacyRequest['status'], string> = { Pending: 'Pendiente', InReview: 'En revisión', Approved: 'Aprobada', Rejected: 'Rechazada', Fulfilled: 'Atendida', Cancelled: 'Cancelada' }
const emptyPolicy: RetentionPolicy = { academicRecordsRetentionYears: null, financialRecordsRetentionYears: null, documentRetentionYears: null, inactiveAccountRetentionDays: null, policyNotes: '' }

export function PrivacyPage() {
  const { user } = useAuth()
  const isManager = user?.roles.some(role => role === 'Owner' || role === 'Admin') === true
    || user?.institutionRole === 'Owner' || user?.institutionRole === 'Admin'
  const [type, setType] = useState<'DataAccess' | 'Erasure'>('DataAccess')
  const [description, setDescription] = useState('')
  const [policyEdits, setPolicyEdits] = useState<Partial<RetentionPolicy>>({})
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  const requestsQuery = useQuery({
    queryKey: ['privacy', 'requests', user?.id, user?.institutionId],
    queryFn: () => apiRequest<PrivacyRequest[]>('/privacy/requests'),
    enabled: Boolean(user?.id && user?.institutionId),
  })
  const institutionQuery = useQuery({
    queryKey: ['privacy', 'institution', user?.institutionId],
    queryFn: async () => {
      const [requests, policy] = await Promise.all([
        apiRequest<PrivacyRequest[]>('/privacy/requests/institution'),
        apiRequest<RetentionPolicy | undefined>('/privacy/retention-policy'),
      ])
      return { requests, policy: policy ?? emptyPolicy }
    },
    enabled: isManager && Boolean(user?.institutionId),
  })

  const mine = requestsQuery.data ?? []
  const all = institutionQuery.data?.requests ?? []
  const policy = { ...emptyPolicy, ...institutionQuery.data?.policy, ...policyEdits }
  const load = useCallback(async () => {
    await requestsQuery.refetch()
    if (isManager) await institutionQuery.refetch()
  }, [requestsQuery, institutionQuery, isManager])

  async function download() {
    try {
      setError('')
      const blob = await apiDownload('/privacy/export')
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url; anchor.download = 'edunation-data-export.json'; anchor.click()
      URL.revokeObjectURL(url); setMessage('Exportación descargada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo exportar.') }
  }
  async function createRequest() {
    setBusy(true); setError(''); setMessage('')
    try {
      await apiRequest('/privacy/requests', { method: 'POST', body: JSON.stringify({ type, description: description.trim() || null }) })
      setDescription(''); await load(); setMessage('Solicitud registrada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo registrar.') }
    finally { setBusy(false) }
  }
  async function cancel(id: string) {
    try { await apiRequest(`/privacy/requests/${id}`, { method: 'DELETE' }); await load() }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cancelar.') }
  }
  async function review(id: string, status: PrivacyRequest['status']) {
    const note = status === 'Rejected' || status === 'Fulfilled'
      ? window.prompt(status === 'Rejected' ? 'Motivo del rechazo:' : 'Describe cómo se atendió:')
      : status === 'Approved' ? 'Solicitud aprobada tras revisión.' : ''
    if ((status === 'Rejected' || status === 'Fulfilled') && !note?.trim()) return
    try {
      await apiRequest(`/privacy/requests/${id}/review`, { method: 'PUT', body: JSON.stringify({ status, note }) })
      await load(); setMessage('Solicitud actualizada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo actualizar.') }
  }
  async function savePolicy() {
    setBusy(true); setError(''); setMessage('')
    try {
      await apiRequest('/privacy/retention-policy', { method: 'PUT', body: JSON.stringify(policy) })
      setPolicyEdits({}); await load(); setMessage('Política guardada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo guardar.') }
    finally { setBusy(false) }
  }
  function setNumber(field: RetentionField, value: string) {
    setPolicyEdits(current => ({ ...current, [field]: value === '' ? null : Number(value) }))
  }

  const queryError = requestsQuery.error instanceof Error ? requestsQuery.error.message
    : institutionQuery.error instanceof Error ? institutionQuery.error.message : ''

  return <section className="page-stack privacy-page students-page">
    <header className="page-header students-heading privacy-heading"><div><p className="eyebrow">CUENTA Y SEGURIDAD</p><h1>Privacidad y datos personales</h1><p>Consulta tus datos y gestiona solicitudes de privacidad en la institución activa.</p></div></header>
    {(error || queryError) && <div className="alert alert-error" role="alert">{error || queryError}</div>}
    {message && <div className="alert alert-success" role="status">{message}</div>}
    <section className="panel privacy-panel students-form-panel">
      <div className="panel-heading students-form-heading privacy-panel-heading"><div><h2>Mis datos personales</h2><p>Descarga una copia de tu cuenta y de los registros vinculados en esta institución.</p></div><button className="button button-primary" onClick={() => void download()}><Download size={16}/> Descargar mis datos</button></div>
      <p className="muted">El archivo incluye perfil, membresía, registros académicos vinculados y metadatos documentales. No incluye archivos adjuntos ni datos de otras instituciones.</p>
    </section>
    <section className="panel">
      <div className="panel-heading"><div><h2>Solicitar gestión de datos</h2><p>Las solicitudes se revisan manualmente. No se elimina información automáticamente.</p></div></div>
      <div className="form-grid students-form privacy-form-grid">
        <label>Tipo de solicitud<select value={type} onChange={e => setType(e.target.value as 'DataAccess' | 'Erasure')}><option value="DataAccess">Acceso / copia de datos</option><option value="Erasure">Solicitud de eliminación</option></select></label>
        <label>Detalles (opcional)<textarea rows={3} maxLength={2000} value={description} onChange={e => setDescription(e.target.value)} placeholder="Describe tu solicitud."/></label>
      </div>
      <button className="button button-primary" disabled={busy} onClick={() => void createRequest()}>Enviar solicitud</button>
    </section>
    <section className="panel">
      <div className="panel-heading"><div><h2>Mis solicitudes</h2><p>Historial de solicitudes de esta institución.</p></div></div>
      {mine.length === 0 ? <p className="muted">Todavía no tienes solicitudes.</p> : <div className="table-wrap students-table-wrap"><table className="students-table"><thead><tr><th>Tipo</th><th>Estado</th><th>Fecha</th><th>Respuesta</th><th/></tr></thead><tbody>{mine.map(item => <tr key={item.id}><td data-label="Tipo">{item.type === 'Erasure' ? 'Eliminación' : 'Acceso a datos'}</td><td data-label="Estado">{statusLabels[item.status]}</td><td data-label="Fecha">{new Date(item.requestedAt).toLocaleDateString()}</td><td data-label="Respuesta">{item.resolutionNote ?? '—'}</td><td data-label="Acciones">{item.status === 'Pending' && <button className="button button-quiet" onClick={() => void cancel(item.id)}>Cancelar</button>}</td></tr>)}</tbody></table></div>}
    </section>
    {isManager && <>
      <section className="panel">
        <div className="panel-heading"><div><h2><ShieldCheck size={18}/> Política de conservación</h2><p>Los períodos son opcionales hasta que la institución los determine conforme a sus obligaciones legales.</p></div></div>
        <div className="form-grid students-form privacy-form-grid">
          <label>Expedientes académicos (años)<input type="number" min="1" max="100" value={policy.academicRecordsRetentionYears ?? ''} onChange={e => setNumber('academicRecordsRetentionYears', e.target.value)}/></label>
          <label>Registros financieros (años)<input type="number" min="1" max="100" value={policy.financialRecordsRetentionYears ?? ''} onChange={e => setNumber('financialRecordsRetentionYears', e.target.value)}/></label>
          <label>Documentos (años)<input type="number" min="1" max="100" value={policy.documentRetentionYears ?? ''} onChange={e => setNumber('documentRetentionYears', e.target.value)}/></label>
          <label>Cuentas inactivas (días)<input type="number" min="1" max="36500" value={policy.inactiveAccountRetentionDays ?? ''} onChange={e => setNumber('inactiveAccountRetentionDays', e.target.value)}/></label>
        </div>
        <label>Base legal y notas<textarea rows={3} maxLength={2000} value={policy.policyNotes ?? ''} onChange={e => setPolicyEdits(current => ({ ...current, policyNotes: e.target.value }))}/></label>
        <p className="muted">EduNation no borra datos automáticamente. La institución debe validar sus plazos y obligaciones antes de aplicar una política.</p>
        <button className="button button-primary" disabled={busy} onClick={() => void savePolicy()}>Guardar política</button>
      </section>
      <section className="panel">
        <div className="panel-heading"><div><h2>Solicitudes de la institución</h2><p>Solo propietarios y administradores autorizados pueden revisarlas.</p></div></div>
        {all.length === 0 ? <p className="muted">No hay solicitudes.</p> : <div className="table-wrap students-table-wrap"><table className="students-table"><thead><tr><th>Solicitante</th><th>Tipo</th><th>Estado</th><th>Fecha</th><th>Acciones</th></tr></thead><tbody>{all.map(item => <tr key={item.id}><td data-label="Solicitante">{item.requesterUserId}</td><td data-label="Tipo">{item.type === 'Erasure' ? 'Eliminación' : 'Acceso'}</td><td data-label="Estado">{statusLabels[item.status]}</td><td data-label="Fecha">{new Date(item.requestedAt).toLocaleDateString()}</td><td data-label="Acciones" className="privacy-actions">{item.status === 'Pending' && <button className="button button-quiet" onClick={() => void review(item.id, 'InReview')}>Revisar</button>}{item.status === 'InReview' && <><button className="button button-quiet" onClick={() => void review(item.id, 'Approved')}>Aprobar</button><button className="button button-quiet" onClick={() => void review(item.id, 'Rejected')}>Rechazar</button></>}{item.status === 'Approved' && <button className="button button-quiet" onClick={() => void review(item.id, 'Fulfilled')}>Marcar atendida</button>}</td></tr>)}</tbody></table></div>}
      </section>
    </>}
  </section>
}
