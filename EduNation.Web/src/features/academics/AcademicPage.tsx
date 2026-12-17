import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { AlertCircle, CalendarDays, BookOpen, Pencil, Plus, Trash2, X } from 'lucide-react'
import {
  createAcademicPeriod, createCourse, deactivateAcademicPeriod, deactivateCourse,
  getAcademicPeriods, getCourses, updateAcademicPeriod, updateCourse,
  type AcademicPeriod, type AcademicPeriodInput, type Course, type CourseInput,
} from './academics-api'

type AcademicTab = 'periods' | 'courses'

const today = new Date().toISOString().slice(0, 10)

export function AcademicPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <AcademicPageContent key={activeInstitutionId} />
}

function AcademicPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [tab, setTab] = useState<AcademicTab>('periods')
  const [showForm, setShowForm] = useState(false)
  const [editingPeriod, setEditingPeriod] = useState<AcademicPeriod | null>(null)
  const [editingCourse, setEditingCourse] = useState<Course | null>(null)
  const queryClient = useQueryClient()
  const periodsQuery = useQuery({ queryKey: ['academic-periods', activeInstitutionId], queryFn: getAcademicPeriods })
  const coursesQuery = useQuery({ queryKey: ['courses', activeInstitutionId], queryFn: getCourses })

  const periodMutation = useMutation({
    mutationFn: (input: AcademicPeriodInput) => editingPeriod
      ? updateAcademicPeriod(editingPeriod.id, input)
      : createAcademicPeriod(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['academic-periods', activeInstitutionId] })
      closeForm()
    },
  })
  const courseMutation = useMutation({
    mutationFn: (input: CourseInput) => editingCourse
      ? updateCourse(editingCourse.id, input)
      : createCourse(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['courses', activeInstitutionId] })
      closeForm()
    },
  })
  const deactivatePeriodMutation = useMutation({
    mutationFn: deactivateAcademicPeriod,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['academic-periods', activeInstitutionId] }),
  })
  const deactivateCourseMutation = useMutation({
    mutationFn: deactivateCourse,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['courses', activeInstitutionId] }),
  })

  const periods = periodsQuery.data ?? []
  const courses = coursesQuery.data ?? []

  function closeForm() {
    setShowForm(false)
    setEditingPeriod(null)
    setEditingCourse(null)
    periodMutation.reset()
    courseMutation.reset()
  }

  function openNewForm() {
    closeForm()
    setShowForm(true)
  }

  function editPeriod(period: AcademicPeriod) {
    setEditingPeriod(period)
    setEditingCourse(null)
    periodMutation.reset()
    setShowForm(true)
  }

  function editCourse(course: Course) {
    setEditingCourse(course)
    setEditingPeriod(null)
    courseMutation.reset()
    setShowForm(true)
  }

  function submitPeriod(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const startDate = String(data.get('startDate'))
    const endDate = String(data.get('endDate'))
    if (endDate < startDate) {
      periodMutation.reset()
      return
    }
    periodMutation.mutate({
      name: String(data.get('name')).trim(),
      code: String(data.get('code')).trim(),
      startDate,
      endDate,
    })
  }

  function submitCourse(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    courseMutation.mutate({
      code: String(data.get('code')).trim(),
      name: String(data.get('name')).trim(),
      description: String(data.get('description')).trim() || null,
      credits: Number(data.get('credits')),
    })
  }

  function confirmDeactivatePeriod(period: AcademicPeriod) {
    if (window.confirm(`¿Desactivar el período académico "${period.name}"? El historial se conservará.`)) {
      deactivatePeriodMutation.mutate(period.id)
    }
  }

  function confirmDeactivateCourse(course: Course) {
    if (window.confirm(`¿Desactivar la asignatura "${course.name}"? El historial se conservará.`)) {
      deactivateCourseMutation.mutate(course.id)
    }
  }

  const currentQuery = tab === 'periods' ? periodsQuery : coursesQuery
  const currentError = tab === 'periods' ? deactivatePeriodMutation.error : deactivateCourseMutation.error

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">CONFIGURACIÓN ACADÉMICA</p>
          <h1>Académico</h1>
          <p className="students-subtitle">Organiza los períodos lectivos y el catálogo de asignaturas de tu institución.</p>
        </div>
        <div className="student-row-actions">
          <Link className="students-secondary-button" to="/academics/settings">Estructura institucional</Link>
          <Link className="students-secondary-button" to="/enrollments">Matrículas</Link>
          <Link className="students-secondary-button" to="/academics/sections">Gestionar secciones</Link>
          <button className="primary-button" onClick={() => showForm ? closeForm() : openNewForm()}>
          {showForm ? <X size={16} /> : <Plus size={16} />}
            {showForm ? 'Cerrar formulario' : tab === 'periods' ? 'Nuevo período' : 'Nueva asignatura'}
          </button>
        </div>
      </section>

      <div className="academic-tabs" role="tablist" aria-label="Secciones académicas">
        <button role="tab" aria-selected={tab === 'periods'} className={tab === 'periods' ? 'academic-tab-active' : ''} onClick={() => { closeForm(); setTab('periods') }}><CalendarDays size={16} />Períodos académicos</button>
        <button role="tab" aria-selected={tab === 'courses'} className={tab === 'courses' ? 'academic-tab-active' : ''} onClick={() => { closeForm(); setTab('courses') }}><BookOpen size={16} />Asignaturas</button>
      </div>

      {showForm && (
        <section className="students-form-panel">
          {tab === 'periods' ? (
            <>
              <div className="students-form-heading"><div><h2>{editingPeriod ? 'Editar período académico' : 'Registrar período académico'}</h2><p>Define el nombre, código y fechas del período.</p></div><button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button></div>
              <form className="students-form" onSubmit={submitPeriod}>
                <label>Nombre<input name="name" required minLength={2} maxLength={120} defaultValue={editingPeriod?.name ?? ''} placeholder="Año escolar 2026–2027" /></label>
                <label>Código<input name="code" required minLength={2} maxLength={30} defaultValue={editingPeriod?.code ?? ''} placeholder="2026-2027" /></label>
                <label>Fecha de inicio<input name="startDate" type="date" required defaultValue={editingPeriod?.startDate.slice(0, 10) ?? today} /></label>
                <label>Fecha de finalización<input name="endDate" type="date" required defaultValue={editingPeriod?.endDate.slice(0, 10) ?? today} /></label>
                {periodMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{periodMutation.error.message}</p>}
                <div className="students-form-actions"><button type="button" className="students-secondary-button" onClick={closeForm}>Cancelar</button><button className="primary-button" type="submit" disabled={periodMutation.isPending}>{periodMutation.isPending ? 'Guardando…' : editingPeriod ? 'Guardar cambios' : 'Guardar período'}</button></div>
              </form>
            </>
          ) : (
            <>
              <div className="students-form-heading"><div><h2>{editingCourse ? 'Editar asignatura' : 'Registrar asignatura'}</h2><p>Define los datos generales de la asignatura.</p></div><button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button></div>
              <form className="students-form" onSubmit={submitCourse}>
                <label>Código<input name="code" required minLength={2} maxLength={30} defaultValue={editingCourse?.code ?? ''} placeholder="MAT-01" /></label>
                <label>Nombre<input name="name" required minLength={2} maxLength={120} defaultValue={editingCourse?.name ?? ''} placeholder="Matemáticas" /></label>
                <label>Créditos<input name="credits" type="number" min="0" max="100" required defaultValue={editingCourse?.credits ?? 0} /></label>
                <label>Descripción<input name="description" maxLength={500} defaultValue={editingCourse?.description ?? ''} placeholder="Descripción opcional" /></label>
                {courseMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{courseMutation.error.message}</p>}
                <div className="students-form-actions"><button type="button" className="students-secondary-button" onClick={closeForm}>Cancelar</button><button className="primary-button" type="submit" disabled={courseMutation.isPending}>{courseMutation.isPending ? 'Guardando…' : editingCourse ? 'Guardar cambios' : 'Guardar asignatura'}</button></div>
              </form>
            </>
          )}
        </section>
      )}

      <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>{tab === 'periods' ? 'Períodos académicos' : 'Catálogo de asignaturas'}</h2><p>{tab === 'periods' ? `${periods.length} períodos registrados` : `${courses.length} asignaturas registradas`}</p></div>
        </div>
        {currentError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}><AlertCircle size={16} />{currentError.message}</p>}
        {currentQuery.isPending ? <div className="students-state">Cargando información académica…</div>
          : currentQuery.isError ? <div className="students-state students-state-error" role="alert"><AlertCircle size={18} />{currentQuery.error.message}</div>
          : tab === 'periods' ? periods.length ? (
            <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Período</th><th>Código</th><th>Inicio</th><th>Finalización</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>
              {periods.map((period) => <tr key={period.id}><td data-label="Período"><strong>{period.name}</strong></td><td data-label="Código">{period.code}</td><td data-label="Inicio">{period.startDate.slice(0, 10)}</td><td data-label="Finalización">{period.endDate.slice(0, 10)}</td><td data-label="Estado"><span className={period.isActive ? 'student-status student-status-active' : 'student-status'}>{period.isActive ? 'Activo' : 'Inactivo'}</span></td><td data-label="Acciones"><div className="student-row-actions"><button aria-label={`Editar ${period.name}`} onClick={() => editPeriod(period)}><Pencil size={15} /></button>{period.isActive && <button aria-label={`Desactivar ${period.name}`} disabled={deactivatePeriodMutation.isPending} onClick={() => confirmDeactivatePeriod(period)}><Trash2 size={15} /></button>}</div></td></tr>)}
            </tbody></table></div>
          ) : <div className="students-empty"><div><CalendarDays size={23} /></div><strong>Aún no hay períodos académicos</strong><p>Registra los períodos lectivos de tu institución.</p></div>
          : courses.length ? (
            <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Asignatura</th><th>Código</th><th>Créditos</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>
              {courses.map((course) => <tr key={course.id}><td data-label="Asignatura"><strong>{course.name}</strong>{course.description && <div className="academic-description">{course.description}</div>}</td><td data-label="Código">{course.code}</td><td data-label="Créditos">{course.credits}</td><td data-label="Estado"><span className={course.isActive ? 'student-status student-status-active' : 'student-status'}>{course.isActive ? 'Activa' : 'Inactiva'}</span></td><td data-label="Acciones"><div className="student-row-actions"><button aria-label={`Editar ${course.name}`} onClick={() => editCourse(course)}><Pencil size={15} /></button>{course.isActive && <button aria-label={`Desactivar ${course.name}`} disabled={deactivateCourseMutation.isPending} onClick={() => confirmDeactivateCourse(course)}><Trash2 size={15} /></button>}</div></td></tr>)}
            </tbody></table></div>
          ) : <div className="students-empty"><div><BookOpen size={23} /></div><strong>Aún no hay asignaturas registradas</strong><p>Agrega asignaturas para organizar la oferta académica.</p></div>
        }
      </section>
    </div>
  )
}
