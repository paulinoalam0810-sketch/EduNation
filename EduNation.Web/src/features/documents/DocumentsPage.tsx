import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useLocation } from 'react-router-dom'
import { AlertCircle, ArchiveRestore, Clock3, Download, FileText, FolderOpen, LoaderCircle, Trash2, UploadCloud } from 'lucide-react'
import { useActiveInstitutionId, useAuth } from '../../app/auth-context'
import { apiDownload, apiRequest } from '../../services/api'

type InstitutionDocument = {
  id: string
  studentId: string | null
  teacherId: string | null
  category: string
  fileName: string
  contentType: string
  length: number
  createdAt: string
  uploadedByUserId: string
}

type DocumentAuditItem = {
  id: string
  action: string
  actorUserId: string
  occurredAt: string
}

const categories = [
  'Identidad', 'Certificado', 'Inscripción', 'Fotografía', 'Expediente académico',
  'Título profesional', 'Contrato', 'Circular', 'Reglamento', 'Formulario', 'Otro',
]

function formatSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat('es-DO', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value))
}

export function DocumentsPage() {
  const institutionId = useActiveInstitutionId()
  return <DocumentsPageContent key={institutionId} />
}

function DocumentsPageContent() {
  const institutionId = useActiveInstitutionId()
  const { user } = useAuth()
  const location = useLocation()
  const queryClient = useQueryClient()
  const params = useMemo(() => new URLSearchParams(location.search), [location.search])
  const studentIdFromRoute = params.get('studentId') ?? ''
  const teacherIdFromRoute = params.get('teacherId') ?? ''
  const personalPortal = ['Student', 'Teacher', 'Guardian', 'Parent'].includes(user?.institutionRole ?? '')
    || (user?.roles.some(role => ['Student', 'Teacher', 'Guardian', 'Parent'].includes(role)) ?? false)
  const [file, setFile] = useState<File | null>(null)
  const [category, setCategory] = useState('Identidad')
  const [studentId, setStudentId] = useState(studentIdFromRoute)
  const [teacherId, setTeacherId] = useState(teacherIdFromRoute)
  const [showDeleted, setShowDeleted] = useState(false)
  const [selectedHistoryId, setSelectedHistoryId] = useState<string | null>(null)
  const [error, setError] = useState('')

  const documentListPath = personalPortal
    ? '/documents/mine'
    : showDeleted
      ? '/documents/deleted'
      : '/documents' + (studentIdFromRoute
        ? '?studentId=' + encodeURIComponent(studentIdFromRoute)
        : teacherIdFromRoute ? '?teacherId=' + encodeURIComponent(teacherIdFromRoute) : '')

  const documentsQuery = useQuery({
    queryKey: ['institution-documents', institutionId, personalPortal, studentIdFromRoute, teacherIdFromRoute, showDeleted],
    queryFn: () => apiRequest<InstitutionDocument[]>(documentListPath),
  })
  const historyQuery = useQuery({
    queryKey: ['document-history', institutionId, selectedHistoryId],
    queryFn: () => apiRequest<DocumentAuditItem[]>(`/documents/${selectedHistoryId}/history`),
    enabled: !!selectedHistoryId && !personalPortal,
  })
  const uploadMutation = useMutation({
    mutationFn: async () => {
      if (!file) throw new Error('Selecciona un archivo.')
      const body = new FormData()
      body.append('file', file)
      body.append('category', category)
      if (studentId.trim()) body.append('studentId', studentId.trim())
      if (teacherId.trim()) body.append('teacherId', teacherId.trim())
      return apiRequest<InstitutionDocument>('/documents', { method: 'POST', body })
    },
    onSuccess: async () => {
      setFile(null)
      setError('')
      await queryClient.invalidateQueries({ queryKey: ['institution-documents', institutionId] })
    },
    onError: cause => setError(cause instanceof Error ? cause.message : 'No se pudo cargar el documento.'),
  })
  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiRequest<void>(`/documents/${id}`, { method: 'DELETE' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['institution-documents', institutionId] }),
    onError: cause => setError(cause instanceof Error ? cause.message : 'No se pudo eliminar el documento.'),
  })
  const restoreMutation = useMutation({
    mutationFn: (id: string) => apiRequest<void>(`/documents/${id}/restore`, { method: 'POST' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['institution-documents', institutionId] }),
    onError: cause => setError(cause instanceof Error ? cause.message : 'No se pudo restaurar el documento.'),
  })

  async function download(document: InstitutionDocument) {
    try {
      const blob = await apiDownload(`/documents/${document.id}/download`)
      const url = URL.createObjectURL(blob)
      const anchor = window.document.createElement('a')
      anchor.href = url
      anchor.download = document.fileName
      anchor.click()
      URL.revokeObjectURL(url)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'No se pudo descargar el documento.')
    }
  }

  return (
    <div className="documents-page">
      <section className="documents-heading">
        <div>
          <p className="eyebrow">GESTIÓN DOCUMENTAL</p>
          <h1>{personalPortal ? 'Mis documentos' : 'Documentos'}</h1>
          <p className="documents-subtitle">Expedientes y archivos protegidos de tu institución.</p>
        </div>
        <div className="documents-security-note"><FolderOpen size={18} /><span>Archivos cifrados y acceso controlado</span></div>
      </section>

      {!personalPortal && (
        <section className="documents-upload-panel">
          <div className="documents-panel-heading">
            <div className="documents-panel-icon"><UploadCloud size={20} /></div>
            <div><h2>Agregar documento</h2><p>PDF, imágenes, DOCX, XLSX o CSV. Máximo 15 MB por archivo.</p></div>
          </div>
          <form className="documents-upload-form" onSubmit={event => { event.preventDefault(); uploadMutation.mutate() }}>
            <label>Categoría
              <select value={category} onChange={event => setCategory(event.target.value)}>
                {categories.map(item => <option key={item} value={item}>{item}</option>)}
              </select>
            </label>
            <label>Archivo
              <input type="file" accept=".pdf,.png,.jpg,.jpeg,.webp,.docx,.xlsx,.csv" onChange={event => setFile(event.target.files?.[0] ?? null)} />
            </label>
            <label>ID de estudiante (opcional)
              <input value={studentId} onChange={event => setStudentId(event.target.value)} placeholder="Vincular a un expediente estudiantil" />
            </label>
            <label>ID de docente (opcional)
              <input value={teacherId} onChange={event => setTeacherId(event.target.value)} placeholder="Vincular a un expediente docente" />
            </label>
            <button className="primary-button" type="submit" disabled={!file || uploadMutation.isPending}>
              {uploadMutation.isPending ? <LoaderCircle size={16} className="documents-spin" /> : <UploadCloud size={16} />}
              {uploadMutation.isPending ? 'Cargando…' : 'Cargar documento'}
            </button>
          </form>
          <p className="documents-upload-hint">Si no vinculas el archivo a un estudiante o docente, será un documento institucional visible para los miembros de la institución.</p>
          {error && <p className="documents-error" role="alert"><AlertCircle size={16} />{error}</p>}
        </section>
      )}

      <section className="documents-list-panel">
        <div className="documents-list-heading">
          <div><h2>{showDeleted ? 'Papelera documental' : 'Archivos disponibles'}</h2><p>{documentsQuery.data ? `${documentsQuery.data.length} documentos` : 'Documentos de tu espacio autorizado'}</p></div>
          {!personalPortal && <button className="documents-toggle-button" onClick={() => { setShowDeleted(value => !value); setError(''); setSelectedHistoryId(null) }}>{showDeleted ? 'Volver a documentos' : 'Ver papelera'}</button>}
        </div>
        {error && <p className="documents-error" role="alert"><AlertCircle size={16} />{error}</p>}
        {documentsQuery.isPending ? <div className="documents-state">Cargando documentos…</div>
          : documentsQuery.isError ? <div className="documents-state documents-state-error" role="alert"><AlertCircle size={18} />{documentsQuery.error.message}</div>
            : documentsQuery.data?.length ? (
              <div className="documents-table-wrap"><table className="documents-table">
                <thead><tr><th>Documento</th><th>Categoría</th><th>Tamaño</th><th>Fecha</th><th>Acciones</th></tr></thead>
                <tbody>{documentsQuery.data.map(item => (
                  <tr key={item.id}>
                    <td data-label="Documento"><div className="documents-file-name"><FileText size={18} /><strong>{item.fileName}</strong></div></td>
                    <td data-label="Categoría">{item.category}</td><td data-label="Tamaño">{formatSize(item.length)}</td>
                    <td data-label="Fecha">{formatDate(item.createdAt)}</td>
                    <td data-label="Acciones"><div className="documents-row-actions">
                      {!showDeleted && <button aria-label={`Descargar ${item.fileName}`} title="Descargar" onClick={() => void download(item)}><Download size={16} /></button>}
                      {!personalPortal && showDeleted && <button aria-label={`Restaurar ${item.fileName}`} title="Restaurar" disabled={restoreMutation.isPending} onClick={() => restoreMutation.mutate(item.id)}><ArchiveRestore size={16} /></button>}
                      {!personalPortal && !showDeleted && <button aria-label={`Historial de ${item.fileName}`} title="Historial" onClick={() => setSelectedHistoryId(value => value === item.id ? null : item.id)}><Clock3 size={16} /></button>}
                      {!personalPortal && !showDeleted && <button aria-label={`Eliminar ${item.fileName}`} title="Eliminar" disabled={deleteMutation.isPending} onClick={() => { if (window.confirm('¿Enviar este documento a la papelera? El archivo se conservará en el historial.')) deleteMutation.mutate(item.id) }}><Trash2 size={16} /></button>}
                    </div></td>
                  </tr>
                ))}</tbody>
              </table></div>
            ) : <div className="documents-empty"><div><FolderOpen size={24} /></div><strong>{showDeleted ? 'La papelera está vacía' : 'No hay documentos disponibles'}</strong><p>Los archivos autorizados aparecerán aquí.</p></div>}
      </section>

      {selectedHistoryId && !personalPortal && (
        <section className="documents-history-panel">
          <div className="documents-list-heading"><div><h2>Historial del documento</h2><p>Registro de carga, descargas, eliminación y restauración.</p></div><button className="documents-toggle-button" onClick={() => setSelectedHistoryId(null)}>Cerrar</button></div>
          {historyQuery.isPending ? <div className="documents-state">Cargando historial…</div>
            : historyQuery.isError ? <div className="documents-state documents-state-error">{historyQuery.error.message}</div>
              : historyQuery.data?.length ? <ul className="documents-history-list">{historyQuery.data.map(item => (
                <li key={item.id}><strong>{item.action}</strong><span>{formatDate(item.occurredAt)}</span><small>{item.actorUserId}</small></li>
              ))}</ul> : <div className="documents-state">No hay eventos registrados.</div>}
        </section>
      )}
    </div>
  )
}
