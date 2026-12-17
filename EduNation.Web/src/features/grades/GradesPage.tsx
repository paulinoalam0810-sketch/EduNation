import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { AlertCircle, BookOpenCheck, ClipboardList, Save } from 'lucide-react'
import { getCourseSections, getSectionCourses, getSectionPeriods, type CourseSection } from '../academics/course-sections-api'
import { getStudents, type Student } from '../students/students-api'
import {
  createEvaluation, createGrade, getEvaluationGrades, getEvaluations, getSectionAcademicReport,
  getSectionEnrollmentsForGrades, publishEvaluation, updateGrade, type EvaluationInput,
} from './grades-api'

async function getAllStudents(): Promise<Student[]> {
  const first = await getStudents('', 1, 100)
  const pages = Math.ceil(first.totalCount / first.pageSize)
  if (pages <= 1) return first.items
  const rest = await Promise.all(Array.from({ length: pages - 1 }, (_, index) => getStudents('', index + 2, 100)))
  return [...first.items, ...rest.flatMap(page => page.items)]
}
function today() {
  const date = new Date()
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
}
const emptyForm = (sectionId: string): EvaluationInput => ({
  courseSectionId: sectionId, name: '', description: null, maxScore: 100, weight: 20, evaluationDate: today(),
})

export function GradesPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <GradesPageContent key={activeInstitutionId} />
}

function GradesPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [sectionId, setSectionId] = useState('')
  const [evaluationId, setEvaluationId] = useState('')
  const [showForm, setShowForm] = useState(false)
  const [form, setForm] = useState<EvaluationInput>(emptyForm(''))
  const [drafts, setDrafts] = useState<Record<string, { score: string; comments: string }>>({})
  const client = useQueryClient()

  const sectionsQ = useQuery({ queryKey: ['grades-sections', activeInstitutionId], queryFn: getCourseSections })
  const coursesQ = useQuery({ queryKey: ['grades-courses', activeInstitutionId], queryFn: getSectionCourses })
  const periodsQ = useQuery({ queryKey: ['grades-periods', activeInstitutionId], queryFn: getSectionPeriods })
  const studentsQ = useQuery({ queryKey: ['grades-students', activeInstitutionId], queryFn: getAllStudents })
  const evaluationsQ = useQuery({ queryKey: ['grades-evaluations', activeInstitutionId, sectionId], queryFn: () => getEvaluations(sectionId), enabled: !!sectionId })
  const enrollmentsQ = useQuery({ queryKey: ['grades-enrollments', activeInstitutionId, sectionId], queryFn: () => getSectionEnrollmentsForGrades(sectionId), enabled: !!sectionId })
  const gradesQ = useQuery({ queryKey: ['evaluation-grades', activeInstitutionId, evaluationId], queryFn: () => getEvaluationGrades(evaluationId), enabled: !!evaluationId })
  const reportQ = useQuery({ queryKey: ['grades-report', activeInstitutionId, sectionId], queryFn: () => getSectionAcademicReport(sectionId), enabled: !!sectionId })

  const sections = (sectionsQ.data ?? []).filter(section => section.isActive)
  const courses = coursesQ.data ?? []
  const periods = periodsQ.data ?? []
  const students = studentsQ.data ?? []
  const evaluations = (evaluationsQ.data ?? []).filter(item => item.isActive)
  const selectedEvaluation = evaluations.find(item => item.id === evaluationId)
  const enrollments = (enrollmentsQ.data ?? []).filter(item => item.status === 0 && item.courseSectionId === sectionId)
  const gradeByEnrollment = useMemo(() => new Map((gradesQ.data ?? []).map(grade => [grade.enrollmentId, grade])), [gradesQ.data])
  const studentById = new Map(students.map(student => [student.id, student]))
  const courseById = new Map(courses.map(course => [course.id, course]))
  const periodById = new Map(periods.map(period => [period.id, period]))
  const sectionLabel = (section: CourseSection) => {
    const course = courseById.get(section.courseId)
    const period = periodById.get(section.academicPeriodId)
    return `${course?.name ?? section.code} · ${section.name || section.code}${period ? ` · ${period.name}` : ''}`
  }
  const totalWeight = evaluations.reduce((sum, item) => sum + item.weight, 0)

  const createMutation = useMutation({
    mutationFn: () => createEvaluation(form),
    onSuccess: async evaluation => {
      await client.invalidateQueries({ queryKey: ['grades-evaluations', activeInstitutionId, sectionId] })
      setEvaluationId(evaluation.id)
      setShowForm(false)
      setForm(emptyForm(sectionId))
    },
  })
  const saveGradesMutation = useMutation({
    mutationFn: async () => {
      if (!selectedEvaluation) throw new Error('Selecciona una evaluación.')
      const changes = enrollments.filter(enrollment => drafts[enrollment.id])
      for (const enrollment of changes) {
        const draft = drafts[enrollment.id]
        const score = Number(draft.score)
        if (!draft.score.trim() || !Number.isFinite(score) || score < 0 || score > selectedEvaluation.maxScore) {
          throw new Error(`La nota de ${studentById.get(enrollment.studentId)?.firstName ?? 'un estudiante'} debe estar entre 0 y ${selectedEvaluation.maxScore}.`)
        }
      }
      let saved = 0
      for (const enrollment of changes) {
        const draft = drafts[enrollment.id]
        const existing = gradeByEnrollment.get(enrollment.id)
        const input = { score: Number(draft.score), comments: draft.comments.trim() || null }
        if (existing) await updateGrade(existing.id, input)
        else await createGrade({ evaluationId: selectedEvaluation.id, enrollmentId: enrollment.id, ...input })
        saved++
      }
      return saved
    },
    onSuccess: () => setDrafts({}),
    onSettled: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ['evaluation-grades', activeInstitutionId, evaluationId] }),
        client.invalidateQueries({ queryKey: ['grades-report', activeInstitutionId, sectionId] }),
      ])
    },
  })
  const publishMutation = useMutation({
    mutationFn: () => publishEvaluation(evaluationId),
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ['grades-evaluations', activeInstitutionId, sectionId] }),
        client.invalidateQueries({ queryKey: ['grades-report', activeInstitutionId, sectionId] }),
      ])
    },
  })

  const loading = sectionsQ.isPending || coursesQ.isPending || periodsQ.isPending || studentsQ.isPending
  const queryError = [sectionsQ, coursesQ, periodsQ, studentsQ, evaluationsQ, enrollmentsQ, gradesQ, reportQ].find(query => query.isError)?.error

  return <div className="students-page">
    <section className="students-heading">
      <div><p className="eyebrow">GESTIÓN ACADÉMICA</p><h1>Evaluaciones y calificaciones</h1><p className="students-subtitle">Define evaluaciones, registra las notas de cada estudiante y consulta los resultados de la sección.</p></div>
      <div className="student-row-actions"><span className="student-status student-status-active"><BookOpenCheck size={14} /> Registro académico</span></div>
    </section>

    <section className="students-form-panel">
      <div className="students-form-heading"><div><h2>Seleccionar sección</h2><p>Las evaluaciones y calificaciones se gestionan por sección académica.</p></div></div>
      <div className="students-form">
        <label>Sección académica<select aria-label="Sección académica" value={sectionId} onChange={event => { setSectionId(event.target.value); setEvaluationId(''); setDrafts({}); setShowForm(false) }}><option value="">Selecciona una sección</option>{sections.map(section => <option key={section.id} value={section.id}>{sectionLabel(section)}</option>)}</select></label>
        <div className="students-form-actions"><button className="primary-button" disabled={!sectionId} onClick={() => { setForm(emptyForm(sectionId)); setShowForm(value => !value) }}>Nueva evaluación</button></div>
      </div>
      {loading && <div className="students-state">Cargando estructura académica…</div>}
      {queryError && <p className="students-error" role="alert"><AlertCircle size={16} />{queryError.message}</p>}
    </section>

    {showForm && sectionId && <section className="students-form-panel">
      <div className="students-form-heading"><div><h2>Crear evaluación</h2><p>La ponderación se expresa como porcentaje del resultado de la sección.</p></div></div>
      <form className="students-form" onSubmit={event => { event.preventDefault(); createMutation.mutate() }}>
        <label>Nombre<input required maxLength={150} value={form.name} onChange={event => setForm(current => ({ ...current, name: event.target.value }))} placeholder="Ej. Examen parcial" /></label>
        <label>Fecha<input required type="date" value={form.evaluationDate} onChange={event => setForm(current => ({ ...current, evaluationDate: event.target.value }))} /></label>
        <label>Puntuación máxima<input required type="number" min="0.01" step="0.01" value={form.maxScore} onChange={event => setForm(current => ({ ...current, maxScore: Number(event.target.value) }))} /></label>
        <label>Ponderación (%)<input required type="number" min="0.01" max="100" step="0.01" value={form.weight} onChange={event => setForm(current => ({ ...current, weight: Number(event.target.value) }))} /></label>
        <label className="students-form-full">Descripción (opcional)<textarea rows={2} maxLength={1000} value={form.description ?? ''} onChange={event => setForm(current => ({ ...current, description: event.target.value || null }))} /></label>
        {createMutation.isError && <p className="students-error" role="alert">{createMutation.error.message}</p>}
        <div className="students-form-actions"><button className="students-secondary-button" type="button" onClick={() => setShowForm(false)}>Cancelar</button><button className="primary-button" disabled={createMutation.isPending || !form.name.trim() || form.maxScore <= 0 || form.weight <= 0 || form.weight > 100}>{createMutation.isPending ? 'Creando…' : 'Crear evaluación'}</button></div>
      </form>
    </section>}

    {sectionId && <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Evaluaciones</h2><p>{evaluations.length} activas · {totalWeight.toFixed(2)}% de ponderación configurada</p></div><ClipboardList size={20} /></div>
      {evaluations.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Evaluación</th><th>Fecha</th><th>Valor máximo</th><th>Ponderación</th><th>Estado</th></tr></thead><tbody>{evaluations.map(item => <tr key={item.id} className={evaluationId === item.id ? 'selected-row' : ''}><td data-label="Evaluación"><button className="table-link-button" onClick={() => { setEvaluationId(item.id); setDrafts({}) }}>{item.name}</button>{item.description && <small className="table-secondary">{item.description}</small>}</td><td data-label="Fecha">{item.evaluationDate}</td><td data-label="Valor máximo">{item.maxScore}</td><td data-label="Ponderación">{item.weight}%</td><td data-label="Estado">{item.isPublished ? 'Publicada' : 'Borrador'}</td></tr>)}</tbody></table></div> : <div className="students-empty"><strong>No hay evaluaciones creadas</strong><p>Crea la primera evaluación para esta sección.</p></div>}
      {totalWeight > 100 && <p className="students-error" role="alert">La ponderación configurada supera el 100%. Revisa las evaluaciones antes de publicar resultados.</p>}
      {totalWeight > 0 && totalWeight < 100 && <p className="students-subtitle">Falta configurar {(100 - totalWeight).toFixed(2)}% de ponderación para completar el 100%.</p>}
    </section>}

    {selectedEvaluation && <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Registro de notas · {selectedEvaluation.name}</h2><p>Ingresa una nota entre 0 y {selectedEvaluation.maxScore}. Solo se guardan los estudiantes con cambios.</p></div>
        {!selectedEvaluation.isPublished && <button className="students-secondary-button" disabled={publishMutation.isPending} onClick={() => publishMutation.mutate()}>{publishMutation.isPending ? 'Publicando…' : 'Publicar evaluación'}</button>}
      </div>
      {selectedEvaluation.isPublished && <p className="student-status student-status-active">Evaluación publicada. Sus notas participan en los resultados académicos.</p>}
      {publishMutation.isError && <p className="students-error" role="alert">{publishMutation.error.message}</p>}
      {enrollments.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Estudiante</th><th>Correo</th><th>Nota / {selectedEvaluation.maxScore}</th><th>Comentario</th><th>Estado</th></tr></thead><tbody>{enrollments.map(enrollment => {
        const student = studentById.get(enrollment.studentId)
        const existing = gradeByEnrollment.get(enrollment.id)
        const draft = drafts[enrollment.id]
        return <tr key={enrollment.id}><td data-label="Estudiante"><strong>{student ? student.firstName + ' ' + student.lastName : 'Estudiante ' + enrollment.studentId.slice(0, 8)}</strong></td><td data-label="Correo">{student?.email ?? '—'}</td><td data-label="Nota"><input aria-label={'Nota de ' + (student?.firstName ?? enrollment.studentId)} type="number" min="0" max={selectedEvaluation.maxScore} step="0.01" value={draft?.score ?? (existing ? String(existing.score) : '')} disabled={selectedEvaluation.isPublished} onChange={event => setDrafts(current => ({ ...current, [enrollment.id]: { score: event.target.value, comments: current[enrollment.id]?.comments ?? existing?.comments ?? '' } }))} placeholder="Sin nota" /></td><td data-label="Comentario"><input aria-label={'Comentario de ' + (student?.firstName ?? enrollment.studentId)} maxLength={1000} value={draft?.comments ?? existing?.comments ?? ''} disabled={selectedEvaluation.isPublished} onChange={event => setDrafts(current => ({ ...current, [enrollment.id]: { score: current[enrollment.id]?.score ?? (existing ? String(existing.score) : ''), comments: event.target.value } }))} placeholder="Opcional" /></td><td data-label="Estado">{existing ? 'Registrada' : 'Pendiente'}</td></tr>
      })}</tbody></table></div> : <div className="students-empty"><strong>No hay matrículas activas</strong><p>No hay estudiantes activos en esta sección para registrar notas.</p></div>}
      {saveGradesMutation.isError && <p className="students-error" role="alert">{saveGradesMutation.error.message}</p>}
      <div className="students-form-actions"><button className="primary-button" disabled={selectedEvaluation.isPublished || !Object.keys(drafts).length || saveGradesMutation.isPending || !enrollments.length} onClick={() => saveGradesMutation.mutate()}><Save size={16} />{saveGradesMutation.isPending ? 'Guardando notas…' : 'Guardar calificaciones'}</button></div>
    </section>}

    {sectionId && reportQ.data && <section className="students-list-panel">
      <div className="students-list-toolbar"><div><h2>Resumen académico</h2><p>Calculado únicamente con evaluaciones publicadas.</p></div></div>
      <div className="academic-stats-grid">
        <div className="academic-stat-card"><span>Estudiantes activos</span><strong>{reportQ.data.activeStudentCount}</strong></div>
        <div className="academic-stat-card"><span>Con calificaciones</span><strong>{reportQ.data.studentsWithPublishedGrades}</strong></div>
        <div className="academic-stat-card"><span>Pendientes</span><strong>{reportQ.data.studentsPendingGrades}</strong></div>
        <div className="academic-stat-card"><span>Promedio de sección</span><strong>{reportQ.data.classAverage === null ? '—' : reportQ.data.classAverage.toFixed(2) + '%'}</strong></div>
      </div>
      <p className="students-subtitle">Mayor resultado: {reportQ.data.highestResult === null ? '—' : reportQ.data.highestResult.toFixed(2) + '%'} · Menor resultado: {reportQ.data.lowestResult === null ? '—' : reportQ.data.lowestResult.toFixed(2) + '%'}</p>
    </section>}
  </div>
}
