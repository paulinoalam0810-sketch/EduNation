import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Building2, ClipboardList, RefreshCw, ShieldCheck } from 'lucide-react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../../app/auth-context'
import { apiRequest } from '../../services/api'

type Institution = {
  id: string
  name: string
  code: string
  country?: string | null
  createdAt: string
  isActive: boolean
}
type AuditItem = {
  id: string
  institutionId: string | null
  action: string
  reason: string
  targetUserId: string | null
  createdAt: string
}
type AuditPage = { page: number; pageSize: number; total: number; items: AuditItem[] }

export function SuperAdminPage() {
  const { user } = useAuth()
  const [page, setPage] = useState(1)
  const [name, setName] = useState('')
  const [code, setCode] = useState('')
  const [reason, setReason] = useState('')
  const queryClient = useQueryClient()
  const isSuperAdmin = user?.roles.includes('SuperAdmin') ?? false
  const institutions = useQuery({
    queryKey: ['superadmin', 'institutions'],
    queryFn: () => apiRequest<Institution[]>('/institutions'),
    enabled: isSuperAdmin && !user?.institutionId,
  })
  const audit = useQuery({
    queryKey: ['superadmin', 'audit', page],
    queryFn: () => apiRequest<AuditPage>('/superadmin/audit?page=' + page + '&pageSize=20'),
    enabled: isSuperAdmin && !user?.institutionId,
  })

  const createInstitution = useMutation({
    mutationFn: () => apiRequest<Institution>('/institutions', {
      method: 'POST', body: JSON.stringify({ name: name.trim(), code: code.trim(), reason: reason.trim() }),
    }),
    onSuccess: async () => {
      setName(''); setCode(''); setReason('')
      await queryClient.invalidateQueries({ queryKey: ['superadmin', 'institutions'] })
      await queryClient.invalidateQueries({ queryKey: ['superadmin', 'audit'] })
    },
  })

  if (!isSuperAdmin || user?.institutionId) return <Navigate to="/" replace />

  const activeCount = institutions.data?.filter(item => item.isActive).length ?? 0

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">CONTROL GLOBAL DE EDUNATION</p>
          <h1>Panel SuperAdmin</h1>
          <p className="students-subtitle">Supervisa las instituciones y revisa las acciones administrativas globales.</p>
        </div>
        <button className="secondary-button" onClick={() => { void institutions.refetch(); void audit.refetch() }}>
          <RefreshCw size={16} /> Actualizar
        </button>
      </section>

      <section className="dashboard-stats">
        <article className="dashboard-stat-card"><span>Instituciones activas</span><strong>{activeCount}</strong><small>Instituciones disponibles para gestión</small><Building2 size={20} /></article>
        <article className="dashboard-stat-card"><span>Eventos de auditoría</span><strong>{audit.data?.total ?? '—'}</strong><small>Acciones globales registradas</small><ClipboardList size={20} /></article>
        <article className="dashboard-stat-card"><span>Alcance administrativo</span><strong>Global</strong><small>Control de la plataforma</small><ShieldCheck size={20} /></article>
      </section>

      <section className="students-form-panel">
        <div className="students-form-heading"><div><h2>Registrar institución</h2><p>El alta global requiere un motivo de auditoría.</p></div></div>
        <form className="students-form" onSubmit={event => { event.preventDefault(); createInstitution.mutate() }}>
          <label>Nombre de la institución<input value={name} onChange={event => setName(event.target.value)} maxLength={150} required /></label>
          <label>Código institucional<input value={code} onChange={event => setCode(event.target.value.toUpperCase())} maxLength={30} required /></label>
          <label>Motivo (10–500 caracteres)<textarea value={reason} onChange={event => setReason(event.target.value)} minLength={10} maxLength={500} required /></label>
          {createInstitution.isError && <p className="students-error" role="alert">{createInstitution.error.message}</p>}
          {createInstitution.isSuccess && <p className="students-success" role="status">Institución registrada correctamente.</p>}
          <div className="students-form-actions"><button className="primary-button" type="submit" disabled={createInstitution.isPending || !name.trim() || !code.trim() || reason.trim().length < 10}>{createInstitution.isPending ? 'Registrando…' : 'Registrar institución'}</button></div>
        </form>
      </section>

      <section className="students-list-panel">
        <div className="students-list-toolbar"><div><h2>Instituciones activas</h2><p>Vista global de instituciones registradas.</p></div></div>
        {institutions.isPending && <p className="students-state">Cargando instituciones…</p>}
        {institutions.isError && <p className="students-error" role="alert">{institutions.error.message}</p>}
        {institutions.data && <div className="students-table-wrap"><table className="students-table">
          <thead><tr><th>Institución</th><th>Código</th><th>País</th><th>Registro</th><th>Estado</th></tr></thead>
          <tbody>{institutions.data.map(item => <tr key={item.id}>
            <td><strong>{item.name}</strong></td><td>{item.code}</td><td>{item.country || '—'}</td>
            <td>{new Intl.DateTimeFormat('es-DO', { dateStyle: 'medium' }).format(new Date(item.createdAt))}</td>
            <td><span className={'student-status ' + (item.isActive ? 'student-status-active' : '')}>{item.isActive ? 'Activa' : 'Inactiva'}</span></td>
          </tr>)}</tbody>
        </table></div>}
      </section>

      <section className="students-list-panel">
        <div className="students-list-toolbar"><div><h2>Auditoría global</h2><p>Acciones privilegiadas registradas y sus motivos.</p></div></div>
        {audit.isPending && <p className="students-state">Cargando auditoría…</p>}
        {audit.isError && <p className="students-error" role="alert">{audit.error.message}</p>}
        {audit.data && <>
          <div className="students-table-wrap"><table className="students-table">
            <thead><tr><th>Fecha</th><th>Acción</th><th>Institución</th><th>Usuario objetivo</th><th>Motivo</th></tr></thead>
            <tbody>{audit.data.items.map(item => <tr key={item.id}>
              <td>{new Intl.DateTimeFormat('es-DO', { dateStyle: 'short', timeStyle: 'short' }).format(new Date(item.createdAt))}</td>
              <td>{item.action}</td><td>{item.institutionId ?? 'Global'}</td><td>{item.targetUserId ?? '—'}</td><td>{item.reason}</td>
            </tr>)}</tbody>
          </table></div>
          <div className="students-pagination">
            <span>{audit.data.total} eventos · Página {audit.data.page}</span>
            <div>
              <button className="secondary-button" disabled={page <= 1} onClick={() => setPage(value => value - 1)}>Anterior</button>
              <button className="secondary-button" disabled={page * audit.data.pageSize >= audit.data.total} onClick={() => setPage(value => value + 1)}>Siguiente</button>
            </div>
          </div>
        </>}
      </section>
    </div>
  )
}
