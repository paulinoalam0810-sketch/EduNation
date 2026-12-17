import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { AlertCircle, ArrowLeft, Pencil, Plus, Trash2, X } from 'lucide-react'
import {
  createCourseSection, deactivateCourseSection, getCourseSections, getInstitutionSubjects,
  getSectionCourses, getSectionPeriods, getSectionTeachers, updateCourseSection,
  type CourseSection, type CourseSectionInput,
} from './course-sections-api'

export function CourseSectionsPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <CourseSectionsPageContent key={activeInstitutionId} />
}

function CourseSectionsPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [showForm, setShowForm] = useState(false)
  const [editing, setEditing] = useState<CourseSection | null>(null)
  const [periodFilter, setPeriodFilter] = useState('')
  const queryClient = useQueryClient()
  const sectionsQuery = useQuery({ queryKey: ['course-sections', activeInstitutionId], queryFn: getCourseSections })
  const subjectsQuery = useQuery({ queryKey: ['institution-subjects', activeInstitutionId], queryFn: getInstitutionSubjects })
  const coursesQuery = useQuery({ queryKey: ['section-courses', activeInstitutionId], queryFn: getSectionCourses })
  const periodsQuery = useQuery({ queryKey: ['section-periods', activeInstitutionId], queryFn: getSectionPeriods })
  const teachersQuery = useQuery({ queryKey: ['section-teachers', activeInstitutionId], queryFn: getSectionTeachers })

  const saveMutation = useMutation({
    mutationFn: (input: CourseSectionInput) => editing
      ? updateCourseSection(editing.id, input)
      : createCourseSection(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['course-sections', activeInstitutionId] })
      closeForm()
    },
  })
  const deactivateMutation = useMutation({
    mutationFn: deactivateCourseSection,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['course-sections', activeInstitutionId] }),
  })

  const sections = sectionsQuery.data ?? []
  const subjects = (subjectsQuery.data ?? []).filter((item) => item.isEnabled)
  const courses = (coursesQuery.data ?? []).filter((item) => item.isActive)
  const periods = (periodsQuery.data ?? []).filter((item) => item.isActive)
  const teachers = (teachersQuery.data ?? []).filter((item) => item.isActive)
  const loading = [sectionsQuery, subjectsQuery, coursesQuery, periodsQuery, teachersQuery].some((query) => query.isPending)
  const lookupError = [subjectsQuery, coursesQuery, periodsQuery, teachersQuery].find((query) => query.isError)?.error
  const visibleSections = sections.filter((section) => !periodFilter || section.academicPeriodId === periodFilter)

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

  function openEdit(section: CourseSection) {
    setEditing(section)
    saveMutation.reset()
    setShowForm(true)
  }

  function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    saveMutation.mutate({
      courseId: String(data.get('courseId')),
      institutionSubjectId: String(data.get('institutionSubjectId')),
      academicPeriodId: String(data.get('academicPeriodId')),
      teacherId: String(data.get('teacherId')) || null,
      code: String(data.get('code')).trim(),
      name: String(data.get('name')).trim() || null,
      capacity: Number(data.get('capacity')),
    })
  }

  function confirmDeactivate(section: CourseSection) {
    if (window.confirm(`¿Desactivar la sección "${section.name || section.code}"? Se conservará su historial.`)) {
      deactivateMutation.mutate(section.id)
    }
  }

  function labelFor<T extends { id: string }>(items: T[], id: string, label: (item: T) => string) {
    const item = items.find((entry) => entry.id === id)
    return item ? label(item) : '—'
  }

  const anyError = sectionsQuery.error ?? lookupError ?? deactivateMutation.error

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">ORGANIZACIÓN ACADÉMICA</p>
          <h1>Secciones académicas</h1>
          <p className="students-subtitle">Organiza las asignaturas por período y asigna docentes y capacidad.</p>
        </div>
        <div className="student-row-actions">
          <Link className="students-secondary-button" to="/academics"><ArrowLeft size={16} /> Volver</Link>
          <button className="primary-button" onClick={() => showForm ? closeForm() : openCreate()}>
            {showForm ? <X size={16} /> : <Plus size={16} />}
            {showForm ? 'Cerrar' : 'Nueva sección'}
          </button>
        </div>
      </section>

      {showForm && (
        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>{editing ? 'Editar sección' : 'Registrar sección'}</h2><p>Selecciona los recursos académicos habilitados para la institución.</p></div>
            <button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button>
          </div>
          <form className="students-form" onSubmit={submit}>
            <label>Asignatura institucional
              <select name="institutionSubjectId" required defaultValue={editing?.institutionSubjectId ?? ''}>
                <option value="">Selecciona una asignatura</option>
                {subjects.map((subject) => <option key={subject.id} value={subject.id}>{subject.displayName}</option>)}
              </select>
            </label>
            <label>Curso / programa
              <select name="courseId" required defaultValue={editing?.courseId ?? ''}>
                <option value="">Selecciona un curso</option>
                {courses.map((course) => <option key={course.id} value={course.id}>{course.code} — {course.name}</option>)}
              </select>
            </label>
            <label>Período académico
              <select name="academicPeriodId" required defaultValue={editing?.academicPeriodId ?? ''}>
                <option value="">Selecciona un período</option>
                {periods.map((period) => <option key={period.id} value={period.id}>{period.name} ({period.code})</option>)}
              </select>
            </label>
            <label>Docente (opcional)
              <select name="teacherId" defaultValue={editing?.teacherId ?? ''}>
                <option value="">Sin asignar</option>
                {teachers.map((teacher) => <option key={teacher.id} value={teacher.id}>{teacher.firstName} {teacher.lastName}</option>)}
              </select>
            </label>
            <label>Código de sección<input name="code" required minLength={1} maxLength={32} defaultValue={editing?.code ?? ''} placeholder="MAT-01-A" /></label>
            <label>Nombre (opcional)<input name="name" maxLength={150} defaultValue={editing?.name ?? ''} placeholder="Matemáticas - Grupo A" /></label>
            <label>Capacidad<input name="capacity" type="number" min="1" required defaultValue={editing?.capacity ?? 30} /></label>
            {subjects.length === 0 && <p className="students-error" role="alert">Primero debes habilitar al menos una asignatura para esta institución.</p>}
            {courses.length === 0 && <p className="students-error" role="alert">No hay cursos activos disponibles.</p>}
            {periods.length === 0 && <p className="students-error" role="alert">No hay períodos académicos activos.</p>}
            {saveMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{saveMutation.error.message}</p>}
            <div className="students-form-actions">
              <button type="button" className="students-secondary-button" onClick={closeForm}>Cancelar</button>
              <button className="primary-button" type="submit" disabled={saveMutation.isPending || !subjects.length || !courses.length || !periods.length}>
                {saveMutation.isPending ? 'Guardando…' : editing ? 'Guardar cambios' : 'Crear sección'}
              </button>
            </div>
          </form>
        </section>
      )}

      <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>Secciones registradas</h2><p>{visibleSections.length} secciones{periodFilter ? ' en el período seleccionado' : ''}</p></div>
          <label>Filtrar por período
            <select aria-label="Filtrar por período" value={periodFilter} onChange={(event) => setPeriodFilter(event.target.value)}>
              <option value="">Todos los períodos</option>
              {periods.map((period) => <option key={period.id} value={period.id}>{period.name}</option>)}
            </select>
          </label>
        </div>
        {anyError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}>{anyError.message}</p>}
        {loading ? <div className="students-state">Cargando secciones y recursos académicos…</div>
          : sectionsQuery.isError ? <div className="students-state students-state-error" role="alert">{sectionsQuery.error.message}</div>
          : visibleSections.length ? (
            <div className="students-table-wrap"><table className="students-table">
              <thead><tr><th>Sección</th><th>Asignatura</th><th>Curso</th><th>Período</th><th>Docente</th><th>Capacidad</th><th>Estado</th><th>Acciones</th></tr></thead>
              <tbody>{visibleSections.map((section) => (
                <tr key={section.id}>
                  <td data-label="Sección"><strong>{section.name || section.code}</strong><div className="academic-description">{section.code}</div></td>
                  <td data-label="Asignatura">{labelFor(subjects, section.institutionSubjectId, (item) => item.displayName)}</td>
                  <td data-label="Curso">{labelFor(courses, section.courseId, (item) => item.name)}</td>
                  <td data-label="Período">{labelFor(periods, section.academicPeriodId, (item) => item.name)}</td>
                  <td data-label="Docente">{section.teacherId ? labelFor(teachers, section.teacherId, (item) => `${item.firstName} ${item.lastName}`) : 'Sin asignar'}</td>
                  <td data-label="Capacidad">{section.capacity}</td>
                  <td data-label="Estado"><span className={section.isActive ? 'student-status student-status-active' : 'student-status'}>{section.isActive ? 'Activa' : 'Inactiva'}</span></td>
                  <td data-label="Acciones"><div className="student-row-actions">
                    <button aria-label={`Editar ${section.name || section.code}`} onClick={() => openEdit(section)}><Pencil size={15} /></button>
                    {section.isActive && <button aria-label={`Desactivar ${section.name || section.code}`} disabled={deactivateMutation.isPending} onClick={() => confirmDeactivate(section)}><Trash2 size={15} /></button>}
                  </div></td>
                </tr>
              ))}</tbody>
            </table></div>
          ) : <div className="students-empty"><strong>No hay secciones para mostrar</strong><p>Registra una sección o cambia el filtro de período.</p></div>}
      </section>
    </div>
  )
}
