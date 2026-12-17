import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { ArrowLeft, CalendarDays, Pencil, Plus, Trash2, X } from 'lucide-react'
import { getCampuses } from './institution-academics-api'
import { getCourseSections, getSectionCourses } from './course-sections-api'
import {
  createCourseSchedule, deactivateCourseSchedule, getCourseSchedules, updateCourseSchedule,
  type CourseSchedule, type CourseScheduleInput,
} from './course-schedules-api'

const days = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado']
const deliveryModes = ['Presencial', 'Virtual', 'Híbrida']

function timeInputValue(value: string) {
  return value.slice(0, 5)
}

export function CourseSchedulesPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <CourseSchedulesPageContent key={activeInstitutionId} />
}

function CourseSchedulesPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const queryClient = useQueryClient()
  const [showForm, setShowForm] = useState(false)
  const [editing, setEditing] = useState<CourseSchedule | null>(null)

  const schedulesQuery = useQuery({
    queryKey: ['course-schedules', activeInstitutionId],
    queryFn: getCourseSchedules,
  })
  const sectionsQuery = useQuery({
    queryKey: ['course-sections', activeInstitutionId],
    queryFn: getCourseSections,
  })
  const coursesQuery = useQuery({
    queryKey: ['section-courses', activeInstitutionId],
    queryFn: getSectionCourses,
  })
  const campusesQuery = useQuery({
    queryKey: ['institution-campuses', activeInstitutionId],
    queryFn: getCampuses,
  })

  const saveMutation = useMutation({
    mutationFn: (input: CourseScheduleInput) => editing
      ? updateCourseSchedule(editing.id, input)
      : createCourseSchedule(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['course-schedules', activeInstitutionId] })
      closeForm()
    },
  })
  const deactivateMutation = useMutation({
    mutationFn: (scheduleId: string) => deactivateCourseSchedule(scheduleId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['course-schedules', activeInstitutionId] }),
  })

  const schedules = schedulesQuery.data ?? []
  const sections = (sectionsQuery.data ?? []).filter(section => section.isActive)
  const courses = coursesQuery.data ?? []
  const campuses = (campusesQuery.data ?? []).filter(campus => campus.isActive)
  const loading = [schedulesQuery, sectionsQuery, coursesQuery, campusesQuery].some(query => query.isPending)
  const error = schedulesQuery.error ?? sectionsQuery.error ?? coursesQuery.error ?? campusesQuery.error
    ?? saveMutation.error ?? deactivateMutation.error

  function closeForm() {
    setShowForm(false)
    setEditing(null)
    saveMutation.reset()
  }

  function openCreate() {
    setEditing(null)
    saveMutation.reset()
    setShowForm(true)
  }

  function openEdit(schedule: CourseSchedule) {
    setEditing(schedule)
    saveMutation.reset()
    setShowForm(true)
  }

  function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const startTime = String(data.get('startTime'))
    const endTime = String(data.get('endTime'))
    saveMutation.mutate({
      courseSectionId: String(data.get('courseSectionId')),
      dayOfWeek: Number(data.get('dayOfWeek')),
      startTime: startTime + ':00',
      endTime: endTime + ':00',
      campusId: String(data.get('campusId')) || null,
      location: String(data.get('location')).trim() || null,
      deliveryMode: Number(data.get('deliveryMode')),
    })
  }

  function confirmDeactivate(schedule: CourseSchedule) {
    if (window.confirm(`¿Desactivar el horario de ${schedule.courseName} · ${schedule.sectionCode}?`)) {
      deactivateMutation.mutate(schedule.id)
    }
  }

  function sectionLabel(schedule: CourseSchedule) {
    return schedule.sectionName
      ? `${schedule.courseName} · ${schedule.sectionName} (${schedule.sectionCode})`
      : `${schedule.courseName} · ${schedule.sectionCode}`
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">ORGANIZACIÓN ACADÉMICA</p>
          <h1>Horarios de clases</h1>
          <p className="students-subtitle">Organiza los días, horas y espacios de cada sección. EduNation detecta cruces de docentes, secciones y aulas.</p>
        </div>
        <div className="student-row-actions">
          <Link className="students-secondary-button" to="/academics"><ArrowLeft size={16} /> Volver</Link>
          <button className="primary-button" onClick={() => showForm ? closeForm() : openCreate()}>
            {showForm ? <X size={16} /> : <Plus size={16} />}
            {showForm ? 'Cerrar' : 'Nuevo horario'}
          </button>
        </div>
      </section>

      {showForm && (
        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>{editing ? 'Editar horario' : 'Programar una clase'}</h2><p>El horario se aplica semanalmente durante el período académico de la sección.</p></div>
            <button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button>
          </div>
          <form className="students-form" onSubmit={submit}>
            <label>Sección académica
              <select name="courseSectionId" required defaultValue={editing?.courseSectionId ?? ''}>
                <option value="">Selecciona una sección</option>
                {sections.map(section => {
                  const course = courses.find(item => item.id === section.courseId)
                  return <option key={section.id} value={section.id}>{course?.name ?? 'Curso'} · {section.name || section.code}</option>
                })}
              </select>
            </label>
            <label>Día de la semana
              <select name="dayOfWeek" required defaultValue={String(editing?.dayOfWeek ?? 1)}>
                {days.map((day, index) => <option key={day} value={index}>{day}</option>)}
              </select>
            </label>
            <label>Hora de inicio
              <input name="startTime" type="time" required defaultValue={editing ? timeInputValue(editing.startTime) : '08:00'} />
            </label>
            <label>Hora de finalización
              <input name="endTime" type="time" required defaultValue={editing ? timeInputValue(editing.endTime) : '09:00'} />
            </label>
            <label>Modalidad
              <select name="deliveryMode" required defaultValue={String(editing?.deliveryMode ?? 0)}>
                {deliveryModes.map((mode, index) => <option key={mode} value={index}>{mode}</option>)}
              </select>
            </label>
            <label>Campus (opcional)
              <select name="campusId" defaultValue={editing?.campusId ?? ''}>
                <option value="">Sin campus asignado</option>
                {campuses.map(campus => <option key={campus.id} value={campus.id}>{campus.name}</option>)}
              </select>
            </label>
            <label className="students-form-wide">Aula o ubicación
              <input name="location" maxLength={120} defaultValue={editing?.location ?? ''} placeholder="Ej. Aula 204, Laboratorio o enlace virtual" />
            </label>
            <div className="students-form-actions">
              <button className="primary-button" type="submit" disabled={saveMutation.isPending || sections.length === 0}>
                <CalendarDays size={16} /> {saveMutation.isPending ? 'Guardando…' : editing ? 'Guardar cambios' : 'Crear horario'}
              </button>
              <button className="students-secondary-button" type="button" onClick={closeForm}>Cancelar</button>
            </div>
          </form>
        </section>
      )}

      {error && <p className="students-error" role="alert">{error instanceof Error ? error.message : 'No fue posible cargar o guardar los horarios.'}</p>}
      {loading ? <div className="students-state">Cargando horarios…</div> : schedules.length === 0 ? (
        <div className="students-empty">
          <div><CalendarDays size={22} /></div>
          <strong>Aún no hay horarios registrados</strong>
          <p>Programa las clases de cada sección para que docentes, estudiantes y tutores puedan consultarlas.</p>
        </div>
      ) : (
        <section className="students-table-card">
          <div className="students-table-heading"><div><h2>Programación semanal</h2><p>{schedules.length} bloques de clase activos</p></div></div>
          <div className="students-table-wrap">
            <table className="students-table">
              <thead><tr><th>Sección</th><th>Día</th><th>Horario</th><th>Docente</th><th>Ubicación</th><th>Modalidad</th><th>Acciones</th></tr></thead>
              <tbody>
                {schedules.map(schedule => (
                  <tr key={schedule.id}>
                    <td data-label="Sección"><strong>{sectionLabel(schedule)}</strong><small>{schedule.academicPeriodName}</small></td>
                    <td data-label="Día">{days[schedule.dayOfWeek] ?? '—'}</td>
                    <td data-label="Horario">{timeInputValue(schedule.startTime)} – {timeInputValue(schedule.endTime)}</td>
                    <td data-label="Docente">{schedule.teacherName ?? 'Sin asignar'}</td>
                    <td data-label="Ubicación">{[schedule.campusName, schedule.location].filter(Boolean).join(' · ') || '—'}</td>
                    <td data-label="Modalidad">{deliveryModes[schedule.deliveryMode] ?? '—'}</td>
                    <td data-label="Acciones"><div className="student-row-actions"><button className="students-icon-button" aria-label={`Editar horario ${schedule.sectionCode}`} onClick={() => openEdit(schedule)}><Pencil size={16} /></button><button className="students-icon-button students-icon-danger" aria-label={`Desactivar horario ${schedule.sectionCode}`} disabled={deactivateMutation.isPending} onClick={() => confirmDeactivate(schedule)}><Trash2 size={16} /></button></div></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  )
}
