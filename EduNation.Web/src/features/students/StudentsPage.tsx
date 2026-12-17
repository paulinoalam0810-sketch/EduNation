import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { AlertCircle, ChevronLeft, ChevronRight, FileText, Pencil, Plus, Search, UserX, Users, X } from 'lucide-react'
import { createStudent, deactivateStudent, getStudents, updateStudent, type Student, type StudentInput } from './students-api'

const studentSchema = z.object({
  firstName: z.string().trim().min(2, 'Escribe al menos 2 caracteres.').max(100),
  lastName: z.string().trim().min(2, 'Escribe al menos 2 caracteres.').max(100),
  email: z.email('Introduce un correo válido.').max(256),
  dateOfBirth: z.string().min(1, 'Selecciona la fecha de nacimiento.').refine(
    (value) => value <= new Date().toISOString().slice(0, 10),
    'La fecha no puede estar en el futuro.',
  ),
})

type StudentFormValues = z.infer<typeof studentSchema>

const maxBirthDate = new Date().toISOString().slice(0, 10)

const dateFormatter = new Intl.DateTimeFormat('es-DO', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  timeZone: 'UTC',
})

export function StudentsPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <StudentsPageContent key={activeInstitutionId} />
}

function StudentsPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [showCreateForm, setShowCreateForm] = useState(false)
  const [editingStudent, setEditingStudent] = useState<Student | null>(null)
  const queryClient = useQueryClient()
  const studentsQuery = useQuery({
    queryKey: ['students', activeInstitutionId, search, page],
    queryFn: () => getStudents(search, page, 10),
  })
  const form = useForm<StudentFormValues>({
    resolver: zodResolver(studentSchema),
    defaultValues: { firstName: '', lastName: '', email: '', dateOfBirth: '' },
  })
  const createMutation = useMutation({
    mutationFn: (input: StudentInput) => createStudent(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['students', activeInstitutionId] })
      form.reset()
      setEditingStudent(null)
      setShowCreateForm(false)
      setPage(1)
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, input }: { id: string; input: StudentInput }) => updateStudent(id, input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['students', activeInstitutionId] })
      form.reset()
      setEditingStudent(null)
      setShowCreateForm(false)
    },
  })
  const deactivateMutation = useMutation({
    mutationFn: (id: string) => deactivateStudent(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['students', activeInstitutionId] }),
  })

  const result = studentsQuery.data
  const totalPages = result ? Math.max(1, Math.ceil(result.totalCount / result.pageSize)) : 1

  function openCreateForm() {
    setEditingStudent(null)
    form.reset({ firstName: '', lastName: '', email: '', dateOfBirth: '' })
    createMutation.reset()
    updateMutation.reset()
    setShowCreateForm(true)
  }

  function openEditForm(student: Student) {
    setEditingStudent(student)
    form.reset({
      firstName: student.firstName,
      lastName: student.lastName,
      email: student.email,
      dateOfBirth: student.dateOfBirth.slice(0, 10),
    })
    createMutation.reset()
    updateMutation.reset()
    setShowCreateForm(true)
  }

  function closeForm() {
    form.reset()
    setEditingStudent(null)
    setShowCreateForm(false)
    createMutation.reset()
    updateMutation.reset()
  }

  function submitStudent(values: StudentFormValues) {
    const input: StudentInput = {
      firstName: values.firstName.trim(),
      lastName: values.lastName.trim(),
      email: values.email.trim(),
      dateOfBirth: values.dateOfBirth,
    }
    if (editingStudent) updateMutation.mutate({ id: editingStudent.id, input })
    else createMutation.mutate(input)
  }

  function confirmDeactivation(student: Student) {
    const confirmed = window.confirm(`¿Deseas desactivar el expediente de ${student.firstName} ${student.lastName}? El registro se conservará.`)
    if (confirmed) deactivateMutation.mutate(student.id)
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">GESTIÓN ACADÉMICA</p>
          <h1>Estudiantes</h1>
          <p className="students-subtitle">Consulta y administra los expedientes de tu institución.</p>
        </div>
        <button className="primary-button" onClick={() => showCreateForm ? closeForm() : openCreateForm()}>
          {showCreateForm ? <X size={16} /> : <Plus size={16} />}
          {showCreateForm ? 'Cerrar formulario' : 'Nuevo estudiante'}
        </button>
      </section>

      {showCreateForm && (
        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>{editingStudent ? 'Editar estudiante' : 'Registrar estudiante'}</h2><p>{editingStudent ? 'Actualiza los datos del expediente.' : 'Completa los datos básicos del expediente.'}</p></div>
            <button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button>
          </div>
          <form className="students-form" onSubmit={form.handleSubmit(submitStudent)}>
            <label>Nombre
              <input {...form.register('firstName')} autoComplete="given-name" placeholder="Nombre" />
              {form.formState.errors.firstName && <small>{form.formState.errors.firstName.message}</small>}
            </label>
            <label>Apellido
              <input {...form.register('lastName')} autoComplete="family-name" placeholder="Apellido" />
              {form.formState.errors.lastName && <small>{form.formState.errors.lastName.message}</small>}
            </label>
            <label>Correo electrónico
              <input {...form.register('email')} type="email" autoComplete="email" placeholder="estudiante@correo.com" />
              {form.formState.errors.email && <small>{form.formState.errors.email.message}</small>}
            </label>
            <label>Fecha de nacimiento
              <input {...form.register('dateOfBirth')} type="date" max={maxBirthDate} />
              {form.formState.errors.dateOfBirth && <small>{form.formState.errors.dateOfBirth.message}</small>}
            </label>
            {(createMutation.isError || updateMutation.isError) && <p className="students-error" role="alert"><AlertCircle size={16} />{(updateMutation.error ?? createMutation.error)?.message}</p>}
            {deactivateMutation.isError && <p className="students-error" role="alert"><AlertCircle size={16} />{deactivateMutation.error.message}</p>}
            <div className="students-form-actions">
              <button className="students-secondary-button" type="button" onClick={closeForm}>Cancelar</button>
              <button className="primary-button" type="submit" disabled={createMutation.isPending || updateMutation.isPending}>
                {createMutation.isPending || updateMutation.isPending ? 'Guardando…' : editingStudent ? 'Guardar cambios' : 'Guardar estudiante'}
              </button>
            </div>
          </form>
        </section>
      )}

      <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>Directorio de estudiantes</h2><p>{result ? `${result.totalCount} registros encontrados` : 'Listado de tu institución'}</p></div>
          <label className="students-search"><Search size={17} /><input value={search} onChange={(event) => { setSearch(event.target.value); setPage(1) }} placeholder="Buscar por nombre o correo…" aria-label="Buscar estudiantes" /></label>
        </div>
        {deactivateMutation.isError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}><AlertCircle size={16} />{deactivateMutation.error.message}</p>}

        {studentsQuery.isPending ? (
          <div className="students-state">Cargando estudiantes…</div>
        ) : studentsQuery.isError ? (
          <div className="students-state students-state-error" role="alert"><AlertCircle size={18} />{studentsQuery.error.message}</div>
        ) : result && result.items.length > 0 ? (
          <>
            <div className="students-table-wrap">
              <table className="students-table">
                <thead><tr><th>Estudiante</th><th>Correo electrónico</th><th>Fecha de nacimiento</th><th>Estado</th><th>Acciones</th></tr></thead>
                <tbody>
                  {result.items.map((student) => (
                    <tr key={student.id}>
                      <td data-label="Estudiante"><div className="student-name-cell"><span>{student.firstName.slice(0, 1)}{student.lastName.slice(0, 1)}</span><strong>{student.firstName} {student.lastName}</strong></div></td>
                      <td data-label="Correo electrónico">{student.email}</td>
                      <td data-label="Fecha de nacimiento">{dateFormatter.format(new Date(`${student.dateOfBirth}T00:00:00Z`))}</td>
                      <td data-label="Estado"><span className={student.isActive ? 'student-status student-status-active' : 'student-status'}>{student.isActive ? 'Activo' : 'Inactivo'}</span></td>
                      <td data-label="Acciones"><div className="student-row-actions"><button aria-label={`Ver documentos de ${student.firstName} ${student.lastName}`} title="Documentos" onClick={() => window.location.assign(`/documents?studentId=${student.id}`)}><FileText size={15} /></button><button aria-label={`Editar ${student.firstName} ${student.lastName}`} title="Editar" onClick={() => openEditForm(student)}><Pencil size={15} /></button>{student.isActive && <button aria-label={`Desactivar ${student.firstName} ${student.lastName}`} title="Desactivar" disabled={deactivateMutation.isPending} onClick={() => confirmDeactivation(student)}><UserX size={15} /></button>}</div></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="students-pagination">
              <span>Mostrando {(page - 1) * 10 + 1}–{Math.min(page * 10, result.totalCount)} de {result.totalCount}</span>
              <div>
                <button aria-label="Página anterior" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}><ChevronLeft size={17} /></button>
                <strong>{page} / {totalPages}</strong>
                <button aria-label="Página siguiente" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}><ChevronRight size={17} /></button>
              </div>
            </div>
          </>
        ) : (
          <div className="students-empty"><div><Users size={23} /></div><strong>{search ? 'No encontramos coincidencias' : 'Aún no hay estudiantes registrados'}</strong><p>{search ? 'Prueba con otro nombre o correo electrónico.' : 'Cuando registres estudiantes, aparecerán en este directorio.'}</p></div>
        )}
      </section>
    </div>
  )
}
