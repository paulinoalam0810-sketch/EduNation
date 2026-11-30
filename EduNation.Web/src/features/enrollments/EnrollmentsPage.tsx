import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { AlertCircle, ArrowLeft, ClipboardList, Plus, X } from 'lucide-react'
import { getAcademicPeriods } from '../academics/academics-api'
import { getSectionCourses } from '../academics/course-sections-api'
import { cancelEnrollment, createEnrollment, getEnrollmentHistory, getEnrollmentSections, getEnrollmentStudents, getEnrollments, type Enrollment } from './enrollments-api'

export function EnrollmentsPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <EnrollmentsPageContent key={activeInstitutionId} />
}

function EnrollmentsPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [showForm, setShowForm] = useState(false)
  const [studentSearch, setStudentSearch] = useState('')
  const [selectedPeriod, setSelectedPeriod] = useState('')
  const [selectedSection, setSelectedSection] = useState('')
  const [historyEnrollment, setHistoryEnrollment] = useState<string | null>(null)
  const client = useQueryClient()
  const studentsQ = useQuery({ queryKey: ['enrollment-students', activeInstitutionId, studentSearch], queryFn: () => getEnrollmentStudents(studentSearch) })
  const sectionsQ = useQuery({ queryKey: ['enrollment-sections', activeInstitutionId], queryFn: getEnrollmentSections })
  const periodsQ = useQuery({ queryKey: ['enrollment-periods', activeInstitutionId], queryFn: getAcademicPeriods })
  const coursesQ = useQuery({ queryKey: ['section-courses', activeInstitutionId], queryFn: getSectionCourses })
  const enrollmentsQ = useQuery({ queryKey: ['enrollments', activeInstitutionId], queryFn: getEnrollments })
  const historyQ = useQuery({ queryKey: ['enrollment-history', activeInstitutionId, historyEnrollment], queryFn: () => getEnrollmentHistory(historyEnrollment!), enabled: !!historyEnrollment })

  const createMutation = useMutation({
    mutationFn: ({ studentId, sectionId }: { studentId: string; sectionId: string }) => createEnrollment(studentId, sectionId),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: ['enrollments', activeInstitutionId] }); setShowForm(false); setSelectedSection('') },
  })
  const cancelMutation = useMutation({ mutationFn: cancelEnrollment, onSuccess: () => client.invalidateQueries({ queryKey: ['enrollments', activeInstitutionId] }) })

  const students = studentsQ.data?.items ?? []
  const sections = (sectionsQ.data ?? []).filter((section) => section.isActive)
  const periods = (periodsQ.data ?? []).filter((period) => period.isActive)
  const courses = coursesQ.data ?? []
  const enrollments = enrollmentsQ.data ?? []
  const activeEnrollments = enrollments.filter((item) => item.status === 0)
  const filteredSections = sections.filter((section) => !selectedPeriod || section.academicPeriodId === selectedPeriod)
  const studentById = new Map(students.map((student) => [student.id, student]))
  const sectionById = new Map(sections.map((section) => [section.id, section]))
  const periodById = new Map(periods.map((period) => [period.id, period]))
  const courseById = new Map(courses.map((course) => [course.id, course]))
  const lookupError = [studentsQ, sectionsQ, periodsQ, coursesQ].find((query) => query.isError)?.error
  const loading = [studentsQ, sectionsQ, periodsQ, coursesQ, enrollmentsQ].some((query) => query.isPending)
  const countFor = (sectionId: string) => activeEnrollments.filter((item) => item.courseSectionId === sectionId).length
  const selectedSectionData = sections.find((section) => section.id === selectedSection)
  const selectedSectionFull = selectedSectionData ? countFor(selectedSectionData.id) >= selectedSectionData.capacity : false
  const alreadyEnrolled = (studentId: string, sectionId: string) => activeEnrollments.some((item) => item.studentId === studentId && item.courseSectionId === sectionId)

  function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const studentId = String(data.get('studentId'))
    const sectionId = String(data.get('sectionId'))
    if (!studentId || !sectionId || alreadyEnrolled(studentId, sectionId) || countFor(sectionId) >= (sections.find((section) => section.id === sectionId)?.capacity ?? 0)) return
    createMutation.mutate({ studentId, sectionId })
  }
  function cancel(item: Enrollment) {
    if (window.confirm('¿Cancelar esta matrícula? El registro y su historial se conservarán.')) cancelMutation.mutate(item.id)
  }
  const studentName = (id: string) => {
    const student = studentById.get(id)
    return student ? student.firstName + ' ' + student.lastName : 'Estudiante no visible en la búsqueda actual'
  }
  const sectionName = (id: string | null) => {
    const section = id ? sectionById.get(id) : null
    return section ? (courseById.get(section.courseId)?.name ?? section.code) + ' · ' + (section.name || section.code) : 'Sección no disponible'
  }

  return <div className="students-page">
    <section className="students-heading">
      <div><p className="eyebrow">GESTIÓN ACADÉMICA</p><h1>Matrículas e inscripciones</h1><p className="students-subtitle">Inscribe estudiantes en secciones y consulta el historial de sus matrículas.</p></div>
      <div className="student-row-actions"><Link className="students-secondary-button" to="/academics"><ArrowLeft size={16} /> Volver</Link><button className="primary-button" onClick={() => setShowForm((value) => !value)}>{showForm ? <X size={16} /> : <Plus size={16} />}{showForm ? 'Cerrar' : 'Nueva matrícula'}</button></div>
    </section>
    {showForm && <section className="students-form-panel">
      <div className="students-form-heading"><div><h2>Inscribir estudiante</h2><p>Selecciona un estudiante y una sección activa con cupos disponibles.</p></div></div>
      <form className="students-form" onSubmit={submit}>
        <label>Estudiante<select name="studentId" required defaultValue=""><option value="">Selecciona un estudiante</option>{students.filter((student) => student.isActive).map((student) => <option key={student.id} value={student.id}>{student.firstName} {student.lastName} — {student.email}</option>)}</select></label>
        <label>Período académico<select value={selectedPeriod} onChange={(event) => { setSelectedPeriod(event.target.value); setSelectedSection('') }}><option value="">Todos los períodos</option>{periods.map((period) => <option key={period.id} value={period.id}>{period.name}</option>)}</select></label>
        <label>Sección<select name="sectionId" required value={selectedSection} onChange={(event) => setSelectedSection(event.target.value)}><option value="">Selecciona una sección</option>{filteredSections.map((section) => { const count = countFor(section.id); const full = count >= section.capacity; const course = courseById.get(section.courseId); return <option key={section.id} value={section.id} disabled={full}>{course?.name ?? section.code} — {section.name || section.code} ({count}/{section.capacity} cupos){full ? ' · Completa' : ''}</option> })}</select></label>
        {selectedSectionData && <p className={selectedSectionFull ? 'students-error' : 'academic-description'}>{countFor(selectedSectionData.id)} de {selectedSectionData.capacity} cupos ocupados.</p>}
        {createMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{createMutation.error.message}</p>}
        <div className="students-form-actions"><button type="button" className="students-secondary-button" onClick={() => setShowForm(false)}>Cancelar</button><button className="primary-button" disabled={createMutation.isPending || !students.length || !sections.length || selectedSectionFull}>{createMutation.isPending ? 'Inscribiendo…' : 'Confirmar matrícula'}</button></div>
      </form>
    </section>}
    <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Matrículas activas</h2><p>{enrollments.length} inscripciones activas</p></div><label>Buscar estudiante<input aria-label="Buscar estudiante en matrículas" value={studentSearch} onChange={(event) => setStudentSearch(event.target.value)} placeholder="Nombre o correo" /></label><label>Período<select aria-label="Filtrar matrículas por período" value={selectedPeriod} onChange={(event) => setSelectedPeriod(event.target.value)}><option value="">Todos</option>{periods.map((period) => <option key={period.id} value={period.id}>{period.name}</option>)}</select></label></div>
      {lookupError && <p className="students-error" role="alert">{lookupError.message}</p>}
      {loading ? <div className="students-state">Cargando estudiantes, secciones y matrículas…</div> : enrollmentsQ.isError ? <div className="students-state students-state-error" role="alert">{enrollmentsQ.error.message}</div> : enrollments.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Estudiante</th><th>Sección</th><th>Período</th><th>Fecha</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{enrollments.filter((item) => { const section = item.courseSectionId ? sectionById.get(item.courseSectionId) : null; return (!selectedPeriod || section?.academicPeriodId === selectedPeriod) && (!studentSearch.trim() || studentById.has(item.studentId)) }).map((item) => {
        const section = item.courseSectionId ? sectionById.get(item.courseSectionId) : null
        return <tr key={item.id}><td><strong>{studentName(item.studentId)}</strong></td><td>{sectionName(item.courseSectionId)}</td><td>{section ? periodById.get(section.academicPeriodId)?.name ?? '—' : '—'}</td><td>{new Date(item.enrolledAt).toLocaleDateString()}</td><td><span className={item.status === 0 ? 'student-status student-status-active' : 'student-status'}>{item.status === 0 ? 'Activa' : 'Cancelada'}</span></td><td><div className="student-row-actions"><button aria-label={'Ver historial de ' + studentName(item.studentId)} onClick={() => setHistoryEnrollment(item.id)}><ClipboardList size={15} /></button>{item.status === 0 && <button aria-label={'Cancelar matrícula de ' + studentName(item.studentId)} disabled={cancelMutation.isPending} onClick={() => cancel(item)}>Cancelar</button>}</div></td></tr>
      })}</tbody></table></div> : <div className="students-empty"><strong>No hay matrículas registradas</strong><p>Las inscripciones que registres aparecerán aquí.</p></div>}
    </section>
    {historyEnrollment && <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Historial de matrícula</h2><p>Registro de cambios y eventos.</p></div><button className="students-secondary-button" onClick={() => setHistoryEnrollment(null)}>Cerrar</button></div>
      {historyQ.isPending ? <div className="students-state">Cargando historial…</div> : historyQ.isError ? <p className="students-error">{historyQ.error.message}</p> : historyQ.data?.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Evento</th><th>Notas</th><th>Fecha</th></tr></thead><tbody>{historyQ.data.map((entry) => <tr key={entry.id}><td>{entry.action}</td><td>{entry.notes || '—'}</td><td>{new Date(entry.occurredAt).toLocaleString()}</td></tr>)}</tbody></table></div> : <div className="students-empty">No hay eventos de historial.</div>}
    </section>}
  </div>
}
