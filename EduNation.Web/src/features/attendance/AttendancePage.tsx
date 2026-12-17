import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { AlertCircle, CalendarCheck, ClipboardCheck, Save } from 'lucide-react'
import { getSectionCourses, getSectionPeriods, getCourseSections, type CourseSection } from '../academics/course-sections-api'
import { getStudents, type Student } from '../students/students-api'
import {
  createAttendance, createAttendanceSession, getAttendanceSessions, getSectionAttendance,
  getSectionAttendanceSummary, getSectionEnrollments, updateAttendance,
  type AttendanceRecord, type AttendanceStatus,
} from './attendance-api'

const statusOptions: { value: AttendanceStatus; label: string }[] = [
  { value: 0, label: 'Presente' }, { value: 1, label: 'Ausente' },
  { value: 2, label: 'Tardanza' }, { value: 3, label: 'Excusa' },
]
function localDate() {
  const now = new Date()
  return [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-')
}
async function getAllStudents(): Promise<Student[]> {
  const first = await getStudents('', 1, 100)
  const pageCount = Math.ceil(first.totalCount / first.pageSize)
  if (pageCount <= 1) return first.items
  const remaining = await Promise.all(Array.from({ length: pageCount - 1 }, (_, index) => getStudents('', index + 2, 100)))
  return [...first.items, ...remaining.flatMap((page) => page.items)]
}

export function AttendancePage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <AttendancePageContent key={activeInstitutionId} />
}

function AttendancePageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [sectionId, setSectionId] = useState('')
  const [date, setDate] = useState(localDate)
  const [sessionId, setSessionId] = useState('')
  const [startTime, setStartTime] = useState('08:00')
  const [topic, setTopic] = useState('')
  const [drafts, setDrafts] = useState<Record<string, AttendanceStatus>>({})
  const client = useQueryClient()

  const sectionsQ = useQuery({ queryKey: ['attendance-sections', activeInstitutionId], queryFn: getCourseSections })
  const periodsQ = useQuery({ queryKey: ['attendance-periods', activeInstitutionId], queryFn: getSectionPeriods })
  const coursesQ = useQuery({ queryKey: ['attendance-courses', activeInstitutionId], queryFn: getSectionCourses })
  const studentsQ = useQuery({ queryKey: ['attendance-students', activeInstitutionId], queryFn: getAllStudents })
  const enrollmentsQ = useQuery({ queryKey: ['attendance-enrollments', activeInstitutionId, sectionId], queryFn: () => getSectionEnrollments(sectionId), enabled: !!sectionId })
  const sessionsQ = useQuery({ queryKey: ['attendance-sessions', activeInstitutionId, sectionId, date], queryFn: () => getAttendanceSessions(sectionId, date), enabled: !!sectionId && !!date })
  const attendanceQ = useQuery({ queryKey: ['section-attendance', activeInstitutionId, sectionId, date], queryFn: () => getSectionAttendance(sectionId, date), enabled: !!sectionId && !!date })
  const summaryQ = useQuery({ queryKey: ['attendance-summary', activeInstitutionId, sectionId], queryFn: () => getSectionAttendanceSummary(sectionId), enabled: !!sectionId })

  const sections = (sectionsQ.data ?? []).filter((section) => section.isActive)
  const periods = periodsQ.data ?? []
  const courses = coursesQ.data ?? []
  const students = studentsQ.data ?? []
  const enrollments = (enrollmentsQ.data ?? []).filter((item) => item.status === 0 && item.courseSectionId === sectionId)
  const sessions = sessionsQ.data ?? []
  const activeSessionId = sessionId || sessions[0]?.id || ''
  const activeSession = sessions.find((session) => session.id === activeSessionId)
  const attendance = attendanceQ.data ?? []
  const studentMap = new Map(students.map((student) => [student.id, student]))
  const sectionMap = new Map(sections.map((section) => [section.id, section]))
  const courseMap = new Map(courses.map((course) => [course.id, course]))
  const periodMap = new Map(periods.map((period) => [period.id, period]))
  const selectedSection = sectionMap.get(sectionId)
  const sectionLabel = (section: CourseSection) => {
    const course = courseMap.get(section.courseId)
    const period = periodMap.get(section.academicPeriodId)
    return `${course?.name ?? section.code} · ${section.name || section.code}${period ? ` · ${period.name}` : ''}`
  }
  const recordByEnrollment = new Map<string, AttendanceRecord>()
  for (const record of attendance) {
    if (record.attendanceSessionId === activeSessionId || record.attendanceSessionId === null) recordByEnrollment.set(record.enrollmentId, record)
  }

  const createSessionMutation = useMutation({
    mutationFn: () => createAttendanceSession({ courseSectionId: sectionId, sessionDate: date, startTime, topic: topic.trim() || null }),
    onSuccess: async (session) => {
      setSessionId(session.id)
      await client.invalidateQueries({ queryKey: ['attendance-sessions', activeInstitutionId, sectionId, date] })
    },
  })
  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!activeSessionId) throw new Error('Primero debes crear una sesión de asistencia.')
      const operations = enrollments.map((enrollment) => async () => {
        const status = drafts[enrollment.id] ?? 0
        const existing = recordByEnrollment.get(enrollment.id)
        return existing ? updateAttendance(existing.id, status) : createAttendance({
          enrollmentId: enrollment.id, attendanceSessionId: activeSessionId, date, status,
        })
      })
      const saved = []
      for (let index = 0; index < operations.length; index += 8) {
        saved.push(...await Promise.all(operations.slice(index, index + 8).map((operation) => operation())))
      }
      return saved
    },
    onSettled: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ['section-attendance', activeInstitutionId, sectionId, date] }),
        client.invalidateQueries({ queryKey: ['attendance-summary', activeInstitutionId, sectionId] }),
      ])
    },
  })

  const loading = sectionsQ.isPending || periodsQ.isPending || coursesQ.isPending || studentsQ.isPending
  const operationalLoading = !!sectionId && (enrollmentsQ.isPending || sessionsQ.isPending || attendanceQ.isPending)
  const error = [sectionsQ, periodsQ, coursesQ, studentsQ, enrollmentsQ, sessionsQ, attendanceQ, summaryQ].find((query) => query.isError)?.error
  const summary = summaryQ.data

  return <div className="students-page">
    <section className="students-heading">
      <div><p className="eyebrow">GESTIÓN ACADÉMICA</p><h1>Control de asistencia</h1><p className="students-subtitle">Registra y consulta la asistencia de estudiantes matriculados en cada sección.</p></div>
      <div className="student-row-actions"><span className="student-status student-status-active"><CalendarCheck size={14} /> Registro por sesión</span></div>
    </section>

    <section className="students-form-panel">
      <div className="students-form-heading"><div><h2>Seleccionar clase</h2><p>Elige una sección y una fecha para consultar o registrar la asistencia.</p></div></div>
      <div className="students-form">
        <label>Sección académica<select aria-label="Sección académica" value={sectionId} onChange={(event) => { setSectionId(event.target.value); setSessionId(''); setDrafts({}) }}><option value="">Selecciona una sección</option>{sections.map((section) => <option key={section.id} value={section.id}>{sectionLabel(section)}</option>)}</select></label>
        <label>Fecha<input aria-label="Fecha de asistencia" type="date" value={date} onChange={(event) => { setDate(event.target.value); setSessionId(''); setDrafts({}) }} /></label>
      </div>
      {loading && <div className="students-state">Cargando estructura académica…</div>}
      {error && <p className="students-error" role="alert"><AlertCircle size={16} />{error.message}</p>}
    </section>

    {sectionId && !operationalLoading && !activeSession && !sessionId && <section className="students-form-panel">
      <div className="students-form-heading"><div><h2>Crear sesión de asistencia</h2><p>No existe una sesión registrada para esta sección y fecha.</p></div></div>
      <form className="students-form" onSubmit={(event) => { event.preventDefault(); createSessionMutation.mutate() }}>
        <label>Hora de inicio<input type="time" value={startTime} onChange={(event) => setStartTime(event.target.value)} required /></label>
        <label>Tema de la clase (opcional)<input value={topic} onChange={(event) => setTopic(event.target.value)} maxLength={300} placeholder="Ej. Introducción a las fracciones" /></label>
        {createSessionMutation.isError && <p className="students-error" role="alert">{createSessionMutation.error.message}</p>}
        <div className="students-form-actions"><button className="primary-button" disabled={createSessionMutation.isPending || !sectionId}>{createSessionMutation.isPending ? 'Creando…' : 'Crear sesión'}</button></div>
      </form>
    </section>}

    {sectionId && !operationalLoading && activeSession && <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Lista de asistencia</h2><p>{selectedSection ? sectionLabel(selectedSection) : ''} · {activeSession.startTime.slice(0, 5)}{activeSession.topic ? ` · ${activeSession.topic}` : ''}</p><p>Los estudiantes nuevos aparecen como presentes por defecto; ajusta los estados antes de guardar.</p></div>
        {sessions.length > 1 && <label>Sesión<select aria-label="Sesión de clase" value={activeSessionId} onChange={(event) => { setSessionId(event.target.value); setDrafts({}) }}>{sessions.map((session) => <option key={session.id} value={session.id}>{session.startTime.slice(0, 5)}{session.topic ? ` · ${session.topic}` : ''}</option>)}</select></label>}
      </div>
      <div className="academic-stats-grid">
        <div className="academic-stat-card"><span>Presentes</span><strong>{enrollments.filter((item) => (drafts[item.id] ?? recordByEnrollment.get(item.id)?.status) === 0).length}</strong></div>
        <div className="academic-stat-card"><span>Ausentes</span><strong>{enrollments.filter((item) => (drafts[item.id] ?? recordByEnrollment.get(item.id)?.status) === 1).length}</strong></div>
        <div className="academic-stat-card"><span>Tardanzas</span><strong>{enrollments.filter((item) => (drafts[item.id] ?? recordByEnrollment.get(item.id)?.status) === 2).length}</strong></div>
        <div className="academic-stat-card"><span>Excusas</span><strong>{enrollments.filter((item) => (drafts[item.id] ?? recordByEnrollment.get(item.id)?.status) === 3).length}</strong></div>
      </div>
      {enrollments.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Estudiante</th><th>Correo</th><th>Estado de asistencia</th><th>Registro</th></tr></thead><tbody>{enrollments.map((enrollment) => {
        const student = studentMap.get(enrollment.studentId)
        const record = recordByEnrollment.get(enrollment.id)
        const status = drafts[enrollment.id] ?? record?.status ?? 0
        return <tr key={enrollment.id}><td data-label="Estudiante"><strong>{student ? student.firstName + ' ' + student.lastName : 'Estudiante ' + enrollment.studentId.slice(0, 8)}</strong></td><td data-label="Correo">{student?.email ?? '—'}</td><td data-label="Estado de asistencia"><select aria-label={'Asistencia de ' + (student?.firstName ?? enrollment.studentId)} value={status} onChange={(event) => setDrafts((current) => ({ ...current, [enrollment.id]: Number(event.target.value) as AttendanceStatus }))}>{statusOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}</select></td><td data-label="Registro">{record ? 'Registrada' : 'Pendiente'}</td></tr>
      })}</tbody></table></div> : <div className="students-empty"><strong>No hay estudiantes matriculados</strong><p>Esta sección no tiene matrículas activas para pasar asistencia.</p></div>}
      {saveMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{saveMutation.error.message}</p>}
      <div className="students-form-actions"><button className="primary-button" disabled={!enrollments.length || saveMutation.isPending || studentsQ.isError} onClick={() => saveMutation.mutate()}><Save size={16} />{saveMutation.isPending ? 'Guardando asistencia…' : 'Guardar asistencia'}</button></div>
    </section>}

    {sectionId && summary && <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Resumen de la sección</h2><p>Acumulado de todas las sesiones registradas.</p></div><ClipboardCheck size={20} /></div>
      <div className="academic-stats-grid">
        <div className="academic-stat-card"><span>Matrículas activas</span><strong>{summary.activeEnrollmentCount}</strong></div>
        <div className="academic-stat-card"><span>Presentes</span><strong>{summary.presentCount}</strong></div>
        <div className="academic-stat-card"><span>Ausentes</span><strong>{summary.absentCount}</strong></div>
        <div className="academic-stat-card"><span>Asistencia efectiva</span><strong>{summary.attendanceRate === null ? '—' : summary.attendanceRate + '%'}</strong></div>
      </div>
    </section>}
  </div>
}
