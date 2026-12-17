import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { AlertCircle, ChevronLeft, ChevronRight, FileText, Pencil, Plus, Search, UserRound, UserX, X } from 'lucide-react'
import { createTeacher, deactivateTeacher, getTeachers, updateTeacher, type Teacher, type TeacherInput } from './teachers-api'

const teacherSchema = z.object({
  firstName: z.string().trim().min(2, 'Escribe al menos 2 caracteres.').max(100),
  lastName: z.string().trim().min(2, 'Escribe al menos 2 caracteres.').max(100),
  email: z.email('Introduce un correo válido.').max(256),
  phoneNumber: z.string().trim().max(30, 'El teléfono es demasiado largo.'),
})

type TeacherFormValues = z.infer<typeof teacherSchema>

export function TeachersPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <TeachersPageContent key={activeInstitutionId} />
}

function TeachersPageContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [showForm, setShowForm] = useState(false)
  const [editingTeacher, setEditingTeacher] = useState<Teacher | null>(null)
  const queryClient = useQueryClient()
  const teachersQuery = useQuery({
    queryKey: ['teachers', activeInstitutionId, search, page],
    queryFn: () => getTeachers(search, page, 10),
  })
  const form = useForm<TeacherFormValues>({
    resolver: zodResolver(teacherSchema),
    defaultValues: { firstName: '', lastName: '', email: '', phoneNumber: '' },
  })

  const createMutation = useMutation({
    mutationFn: (input: TeacherInput) => createTeacher(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['teachers', activeInstitutionId] })
      closeForm()
      setPage(1)
    },
  })
  const updateMutation = useMutation({
    mutationFn: ({ id, input }: { id: string; input: TeacherInput }) => updateTeacher(id, input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['teachers', activeInstitutionId] })
      closeForm()
    },
  })
  const deactivateMutation = useMutation({
    mutationFn: (id: string) => deactivateTeacher(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['teachers', activeInstitutionId] }),
  })

  const result = teachersQuery.data
  const totalPages = result ? Math.max(1, Math.ceil(result.totalCount / result.pageSize)) : 1

  function closeForm() {
    form.reset()
    setEditingTeacher(null)
    setShowForm(false)
    createMutation.reset()
    updateMutation.reset()
  }

  function openCreateForm() {
    closeForm()
    setShowForm(true)
  }

  function openEditForm(teacher: Teacher) {
    setEditingTeacher(teacher)
    form.reset({
      firstName: teacher.firstName,
      lastName: teacher.lastName,
      email: teacher.email,
      phoneNumber: teacher.phoneNumber ?? '',
    })
    createMutation.reset()
    updateMutation.reset()
    setShowForm(true)
  }

  function submitTeacher(values: TeacherFormValues) {
    const input: TeacherInput = {
      firstName: values.firstName.trim(),
      lastName: values.lastName.trim(),
      email: values.email.trim(),
      phoneNumber: values.phoneNumber.trim() || null,
    }
    if (editingTeacher) updateMutation.mutate({ id: editingTeacher.id, input })
    else createMutation.mutate(input)
  }

  function confirmDeactivation(teacher: Teacher) {
    if (window.confirm(`¿Deseas desactivar el expediente de ${teacher.firstName} ${teacher.lastName}? El registro se conservará.`)) {
      deactivateMutation.mutate(teacher.id)
    }
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">GESTIÓN ACADÉMICA</p>
          <h1>Docentes</h1>
          <p className="students-subtitle">Consulta y administra el personal docente de tu institución.</p>
        </div>
        <button className="primary-button" onClick={() => showForm ? closeForm() : openCreateForm()}>
          {showForm ? <X size={16} /> : <Plus size={16} />}
          {showForm ? 'Cerrar formulario' : 'Nuevo docente'}
        </button>
      </section>

      {showForm && (
        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>{editingTeacher ? 'Editar docente' : 'Registrar docente'}</h2><p>{editingTeacher ? 'Actualiza los datos del expediente.' : 'Completa los datos básicos del docente.'}</p></div>
            <button className="students-icon-button" aria-label="Cerrar formulario" onClick={closeForm}><X size={18} /></button>
          </div>
          <form className="students-form" onSubmit={form.handleSubmit(submitTeacher)}>
            <label>Nombre
              <input {...form.register('firstName')} autoComplete="given-name" placeholder="Nombre" />
              {form.formState.errors.firstName && <small>{form.formState.errors.firstName.message}</small>}
            </label>
            <label>Apellido
              <input {...form.register('lastName')} autoComplete="family-name" placeholder="Apellido" />
              {form.formState.errors.lastName && <small>{form.formState.errors.lastName.message}</small>}
            </label>
            <label>Correo electrónico
              <input {...form.register('email')} type="email" autoComplete="email" placeholder="docente@correo.com" />
              {form.formState.errors.email && <small>{form.formState.errors.email.message}</small>}
            </label>
            <label>Teléfono
              <input {...form.register('phoneNumber')} type="tel" autoComplete="tel" placeholder="+1 809 000 0000" />
              {form.formState.errors.phoneNumber && <small>{form.formState.errors.phoneNumber.message}</small>}
            </label>
            {(createMutation.isError || updateMutation.isError) && <p className="students-error" role="alert"><AlertCircle size={16} />{(updateMutation.error ?? createMutation.error)?.message}</p>}
            <div className="students-form-actions">
              <button className="students-secondary-button" type="button" onClick={closeForm}>Cancelar</button>
              <button className="primary-button" type="submit" disabled={createMutation.isPending || updateMutation.isPending}>
                {createMutation.isPending || updateMutation.isPending ? 'Guardando…' : editingTeacher ? 'Guardar cambios' : 'Guardar docente'}
              </button>
            </div>
          </form>
        </section>
      )}

      <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>Directorio de docentes</h2><p>{result ? `${result.totalCount} registros encontrados` : 'Personal docente de tu institución'}</p></div>
          <label className="students-search"><Search size={17} /><input value={search} onChange={(event) => { setSearch(event.target.value); setPage(1) }} placeholder="Buscar por nombre o correo…" aria-label="Buscar docentes" /></label>
        </div>
        {deactivateMutation.isError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}><AlertCircle size={16} />{deactivateMutation.error.message}</p>}

        {teachersQuery.isPending ? (
          <div className="students-state">Cargando docentes…</div>
        ) : teachersQuery.isError ? (
          <div className="students-state students-state-error" role="alert"><AlertCircle size={18} />{teachersQuery.error.message}</div>
        ) : result && result.items.length > 0 ? (
          <>
            <div className="students-table-wrap">
              <table className="students-table">
                <thead><tr><th>Docente</th><th>Correo electrónico</th><th>Teléfono</th><th>Estado</th><th>Acciones</th></tr></thead>
                <tbody>
                  {result.items.map((teacher) => (
                    <tr key={teacher.id}>
                      <td data-label="Docente"><div className="student-name-cell"><span>{teacher.firstName.slice(0, 1)}{teacher.lastName.slice(0, 1)}</span><strong>{teacher.firstName} {teacher.lastName}</strong></div></td>
                      <td data-label="Correo electrónico">{teacher.email}</td>
                      <td data-label="Teléfono">{teacher.phoneNumber || '-'}</td>
                      <td data-label="Estado"><span className={teacher.isActive ? 'student-status student-status-active' : 'student-status'}>{teacher.isActive ? 'Activo' : 'Inactivo'}</span></td>
                      <td data-label="Acciones"><div className="student-row-actions"><button aria-label={`Ver documentos de ${teacher.firstName} ${teacher.lastName}`} title="Documentos" onClick={() => window.location.assign(`/documents?teacherId=${teacher.id}`)}><FileText size={15} /></button><button aria-label={`Editar ${teacher.firstName} ${teacher.lastName}`} title="Editar" onClick={() => openEditForm(teacher)}><Pencil size={15} /></button>{teacher.isActive && <button aria-label={`Desactivar ${teacher.firstName} ${teacher.lastName}`} title="Desactivar" disabled={deactivateMutation.isPending} onClick={() => confirmDeactivation(teacher)}><UserX size={15} /></button>}</div></td>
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
          <div className="students-empty"><div><UserRound size={23} /></div><strong>{search ? 'No encontramos coincidencias' : 'Aún no hay docentes registrados'}</strong><p>{search ? 'Prueba con otro nombre o correo electrónico.' : 'Cuando registres docentes, aparecerán en este directorio.'}</p></div>
        )}
      </section>
    </div>
  )
}
