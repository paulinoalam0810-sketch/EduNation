import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useActiveInstitutionId } from '../../app/auth-context'
import { ArrowLeft, Building2, BookOpen, GraduationCap, Pencil, Trash2 } from 'lucide-react'
import {
  createCampus, createEducationGrade, createInstitutionLevel, deactivateCampus, deactivateEducationGrade,
  enableInstitutionSubject, getCampuses, getEducationGrades, getInstitutionLevels, getInstitutionSubjectsAdmin,
  getStandardLevels, getSubjectCatalog, renameInstitutionLevel, renameInstitutionSubject, requestNewSubject,
  setInstitutionLevelEnabled, setInstitutionSubjectEnabled, updateCampus, updateEducationGrade,
  type Campus, type CampusInput, type EducationGrade, type GradeInput,
} from './institution-academics-api'

type Tab = 'campuses' | 'levels' | 'subjects'

export function InstitutionAcademicSettingsPage() {
  const activeInstitutionId = useActiveInstitutionId()
  return <InstitutionAcademicSettingsContent key={activeInstitutionId} />
}

function InstitutionAcademicSettingsContent() {
  const activeInstitutionId = useActiveInstitutionId()
  const [tab, setTab] = useState<Tab>('campuses')
  const [editingCampus, setEditingCampus] = useState<Campus | null>(null)
  const [editingGrade, setEditingGrade] = useState<EducationGrade | null>(null)
  const [selectedLevel, setSelectedLevel] = useState('')
  const [message, setMessage] = useState('')
  const client = useQueryClient()
  const campusesQ = useQuery({ queryKey: ['academic-campuses', activeInstitutionId], queryFn: getCampuses })
  const standardQ = useQuery({ queryKey: ['standard-levels'], queryFn: getStandardLevels })
  const levelsQ = useQuery({ queryKey: ['institution-levels', activeInstitutionId], queryFn: getInstitutionLevels })
  const catalogQ = useQuery({ queryKey: ['subject-catalog'], queryFn: getSubjectCatalog })
  const institutionSubjectsQ = useQuery({ queryKey: ['institution-subjects-admin', activeInstitutionId], queryFn: getInstitutionSubjectsAdmin })
  const gradesQ = useQuery({ queryKey: ['education-grades', activeInstitutionId, selectedLevel], queryFn: () => getEducationGrades(selectedLevel), enabled: !!selectedLevel })

  const refresh = async (...keys: string[]) => Promise.all(keys.map((key) => client.invalidateQueries({ queryKey: [key, activeInstitutionId] })))
  const campusSave = useMutation({
    mutationFn: (input: CampusInput) => editingCampus ? updateCampus(editingCampus.id, input) : createCampus(input),
    onSuccess: async () => { await refresh('academic-campuses'); setEditingCampus(null); setMessage('Campus guardado correctamente.') },
  })
  const campusDeactivate = useMutation({
    mutationFn: deactivateCampus,
    onSuccess: async () => { await refresh('academic-campuses'); setMessage('Campus desactivado correctamente.') },
  })
  const levelCreate = useMutation({
    mutationFn: createInstitutionLevel,
    onSuccess: async () => { await refresh('institution-levels'); setMessage('Nivel agregado correctamente.') },
  })
  const levelRename = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => renameInstitutionLevel(id, name),
    onSuccess: async () => { await refresh('institution-levels'); setMessage('Nombre del nivel actualizado.') },
  })
  const levelEnable = useMutation({
    mutationFn: ({ id, enabled }: { id: string; enabled: boolean }) => setInstitutionLevelEnabled(id, enabled),
    onSuccess: async () => { await refresh('institution-levels'); setMessage('Estado del nivel actualizado.') },
  })
  const gradeSave = useMutation({
    mutationFn: ({ levelId, input }: { levelId: string; input: GradeInput }) => editingGrade ? updateEducationGrade(editingGrade.id, input) : createEducationGrade(levelId, input),
    onSuccess: async () => { await refresh('education-grades'); setEditingGrade(null); setMessage('Grado guardado correctamente.') },
  })
  const gradeDeactivate = useMutation({
    mutationFn: deactivateEducationGrade,
    onSuccess: async () => { await refresh('education-grades'); setMessage('Grado desactivado correctamente.') },
  })
  const subjectEnable = useMutation({
    mutationFn: ({ catalogId, name }: { catalogId: string; name: string }) => enableInstitutionSubject(catalogId, name),
    onSuccess: async () => { await refresh('institution-subjects-admin'); setMessage('Asignatura habilitada para la institución.') },
  })
  const subjectRename = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => renameInstitutionSubject(id, name),
    onSuccess: async () => { await refresh('institution-subjects-admin'); setMessage('Nombre de la asignatura actualizado.') },
  })
  const subjectToggle = useMutation({
    mutationFn: ({ id, enabled }: { id: string; enabled: boolean }) => setInstitutionSubjectEnabled(id, enabled),
    onSuccess: async () => { await refresh('institution-subjects-admin'); setMessage('Disponibilidad de la asignatura actualizada.') },
  })
  const subjectRequest = useMutation({ mutationFn: ({ name, description }: { name: string; description: string | null }) => requestNewSubject(name, description), onSuccess: () => setMessage('Solicitud enviada para revisión del catálogo global.') })

  const campuses = campusesQ.data ?? []
  const levels = levelsQ.data ?? []
  const standards = standardQ.data ?? []
  const institutionSubjects = institutionSubjectsQ.data ?? []
  const catalog = catalogQ.data ?? []
  const grades = gradesQ.data ?? []
  const busy = [campusesQ, levelsQ, standardQ, catalogQ, institutionSubjectsQ].some((q) => q.isPending)
  const error = [campusesQ, levelsQ, standardQ, catalogQ, institutionSubjectsQ, gradesQ].find((q) => q.isError)?.error
    ?? campusSave.error ?? campusDeactivate.error ?? levelCreate.error ?? levelRename.error ?? levelEnable.error
    ?? gradeSave.error ?? gradeDeactivate.error ?? subjectEnable.error ?? subjectRename.error
    ?? subjectToggle.error ?? subjectRequest.error

  function submitCampus(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    campusSave.mutate({ code: String(data.get('code')).trim(), name: String(data.get('name')).trim(), address: String(data.get('address')).trim() || null, isMain: data.get('isMain') === 'on' })
  }
  function submitLevel(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const standardId = String(data.get('standardLevelId'))
    const custom = standardId === 'custom'
    levelCreate.mutate({ standardLevelId: custom ? null : standardId, code: String(data.get('code')).trim(), displayName: String(data.get('displayName')).trim(), sortOrder: Number(data.get('sortOrder')), isCustom: custom })
  }
  function submitGrade(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    gradeSave.mutate({ levelId: selectedLevel, input: { code: String(data.get('code')).trim(), name: String(data.get('name')).trim(), sortOrder: Number(data.get('sortOrder')) } })
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div><p className="eyebrow">CONFIGURACIÓN INSTITUCIONAL</p><h1>Estructura académica</h1><p className="students-subtitle">Administra campus, niveles educativos, grados y asignaturas habilitadas.</p></div>
        <Link className="students-secondary-button" to="/academics"><ArrowLeft size={16} /> Volver a académico</Link>
      </section>
      <div className="academic-tabs" role="tablist" aria-label="Configuración académica">
        <button role="tab" aria-selected={tab === 'campuses'} className={tab === 'campuses' ? 'academic-tab-active' : ''} onClick={() => setTab('campuses')}><Building2 size={16} />Campus</button>
        <button role="tab" aria-selected={tab === 'levels'} className={tab === 'levels' ? 'academic-tab-active' : ''} onClick={() => setTab('levels')}><GraduationCap size={16} />Niveles y grados</button>
        <button role="tab" aria-selected={tab === 'subjects'} className={tab === 'subjects' ? 'academic-tab-active' : ''} onClick={() => setTab('subjects')}><BookOpen size={16} />Asignaturas</button>
      </div>
      {message && <p className="students-success" role="status">{message}<button onClick={() => setMessage('')} aria-label="Cerrar mensaje">×</button></p>}
      {error && <p className="students-error" role="alert">{error.message}</p>}
      {busy ? <div className="students-state">Cargando configuración académica…</div> : (
        <>
          {tab === 'campuses' && <>
            <section className="students-form-panel">
              <div className="students-form-heading"><div><h2>{editingCampus ? 'Editar campus' : 'Registrar campus'}</h2><p>Define las sedes físicas de tu institución.</p></div></div>
              <form key={editingCampus?.id ?? 'new-campus'} className="students-form" onSubmit={submitCampus}>
                <label>Código<input name="code" required maxLength={32} defaultValue={editingCampus?.code ?? ''} placeholder="SEDE-01" /></label>
                <label>Nombre<input name="name" required maxLength={150} defaultValue={editingCampus?.name ?? ''} placeholder="Campus principal" /></label>
                <label>Dirección<input name="address" maxLength={500} defaultValue={editingCampus?.address ?? ''} placeholder="Dirección (opcional)" /></label>
                <label className="academic-checkbox"><input name="isMain" type="checkbox" defaultChecked={editingCampus?.isMain ?? false} /> Campus principal</label>
                <div className="students-form-actions">{editingCampus && <button type="button" className="students-secondary-button" onClick={() => setEditingCampus(null)}>Cancelar edición</button>}<button className="primary-button" disabled={campusSave.isPending}>{campusSave.isPending ? 'Guardando…' : editingCampus ? 'Guardar cambios' : 'Agregar campus'}</button></div>
              </form>
            </section>
            <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Campus registrados</h2><p>{campuses.length} campus</p></div></div>
              {campuses.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Campus</th><th>Código</th><th>Dirección</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{campuses.map((campus) => <tr key={campus.id}><td><strong>{campus.name}</strong>{campus.isMain && <span className="academic-description"> · Principal</span>}</td><td>{campus.code}</td><td>{campus.address || '—'}</td><td>{campus.isActive ? 'Activo' : 'Inactivo'}</td><td><div className="student-row-actions"><button aria-label={'Editar ' + campus.name} onClick={() => setEditingCampus(campus)}><Pencil size={15} /></button>{campus.isActive && <button aria-label={'Desactivar ' + campus.name} onClick={() => window.confirm('¿Desactivar este campus?') && campusDeactivate.mutate(campus.id)}><Trash2 size={15} /></button>}</div></td></tr>)}</tbody></table></div> : <div className="students-empty"><strong>No hay campus registrados</strong></div>}
            </section>
          </>}
          {tab === 'levels' && <>
            <section className="students-form-panel"><div className="students-form-heading"><div><h2>Agregar nivel educativo</h2><p>Activa uno de los niveles estándar o crea un nivel propio de la institución.</p></div></div>
              <form className="students-form" onSubmit={submitLevel}>
                <label>Tipo de nivel<select name="standardLevelId" required defaultValue=""><option value="" disabled>Selecciona el tipo</option>{standards.filter((s) => !levels.some((l) => l.standardLevelId === s.id)).map((s) => <option key={s.id} value={s.id}>{s.defaultName}</option>)}<option value="custom">Nivel personalizado</option></select></label>
                <label>Código<input name="code" required maxLength={32} placeholder="INICIAL / PREESCOLAR" /></label>
                <label>Nombre visible<input name="displayName" required maxLength={120} placeholder="Nombre que verá la comunidad" /></label>
                <label>Orden<input name="sortOrder" type="number" min="1" required defaultValue={levels.length + 1} /></label>
                <button className="primary-button" disabled={levelCreate.isPending}>{levelCreate.isPending ? 'Guardando…' : 'Agregar nivel'}</button>
              </form>
            </section>
            <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Niveles de la institución</h2><p>{levels.length} niveles configurados</p></div></div>
              {levels.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Nivel</th><th>Código</th><th>Tipo</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{levels.map((level) => <tr key={level.id}><td><strong>{level.displayName}</strong></td><td>{level.code}</td><td>{level.isCustom ? 'Personalizado' : 'Estándar'}</td><td>{level.isEnabled ? 'Habilitado' : 'Deshabilitado'}</td><td><div className="student-row-actions"><button aria-label={'Renombrar ' + level.displayName} onClick={() => { const name = window.prompt('Nuevo nombre visible', level.displayName); if (name?.trim()) levelRename.mutate({ id: level.id, name: name.trim() }) }}><Pencil size={15} /></button><button onClick={() => levelEnable.mutate({ id: level.id, enabled: !level.isEnabled })}>{level.isEnabled ? 'Deshabilitar' : 'Habilitar'}</button><button onClick={() => setSelectedLevel(level.id)}>Ver grados</button></div></td></tr>)}</tbody></table></div> : <div className="students-empty"><strong>Aún no hay niveles configurados</strong></div>}
            </section>
            <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Grados</h2><p>Selecciona un nivel para administrar sus grados.</p></div><select aria-label="Nivel para grados" value={selectedLevel} onChange={(e) => { setSelectedLevel(e.target.value); setEditingGrade(null) }}><option value="">Selecciona un nivel</option>{levels.filter((l) => l.isEnabled).map((l) => <option key={l.id} value={l.id}>{l.displayName}</option>)}</select></div>
              {selectedLevel && <><form key={editingGrade?.id ?? selectedLevel} className="students-form" onSubmit={submitGrade}><label>Código<input name="code" required defaultValue={editingGrade?.code ?? ''} placeholder="1RO" /></label><label>Nombre<input name="name" required defaultValue={editingGrade?.name ?? ''} placeholder="Primer grado" /></label><label>Orden<input name="sortOrder" type="number" min="1" required defaultValue={editingGrade?.sortOrder ?? grades.length + 1} /></label><div className="students-form-actions">{editingGrade && <button type="button" className="students-secondary-button" onClick={() => setEditingGrade(null)}>Cancelar</button>}<button className="primary-button">{editingGrade ? 'Guardar grado' : 'Agregar grado'}</button></div></form>
                {gradesQ.isPending ? <div className="students-state">Cargando grados…</div> : grades.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Grado</th><th>Código</th><th>Orden</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{grades.map((grade) => <tr key={grade.id}><td>{grade.name}</td><td>{grade.code}</td><td>{grade.sortOrder}</td><td>{grade.isActive ? 'Activo' : 'Inactivo'}</td><td><div className="student-row-actions"><button onClick={() => setEditingGrade(grade)} aria-label={'Editar ' + grade.name}><Pencil size={15} /></button>{grade.isActive && <button onClick={() => window.confirm('¿Desactivar este grado?') && gradeDeactivate.mutate(grade.id)} aria-label={'Desactivar ' + grade.name}><Trash2 size={15} /></button>}</div></td></tr>)}</tbody></table></div> : <div className="students-empty"><strong>Este nivel aún no tiene grados</strong></div>}</>}
            </section>
          </>}
          {tab === 'subjects' && <>
            <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Catálogo global de asignaturas</h2><p>Catálogo administrado globalmente; aquí solo habilitas materias para tu institución.</p></div></div>
              {catalog.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Asignatura</th><th>Código</th><th>Descripción</th><th>Disponibilidad</th><th>Acción</th></tr></thead><tbody>{catalog.map((subject) => { const enabled = institutionSubjects.some((s) => s.subjectCatalogItemId === subject.id); return <tr key={subject.id}><td><strong>{subject.name}</strong></td><td>{subject.code}</td><td>{subject.description || '—'}</td><td>{enabled ? (institutionSubjects.find((s) => s.subjectCatalogItemId === subject.id)?.isEnabled ? 'Habilitada' : 'Deshabilitada') : 'No agregada'}</td><td>{enabled ? <button className="students-secondary-button" onClick={() => { const current = institutionSubjects.find((s) => s.subjectCatalogItemId === subject.id)!; subjectToggle.mutate({ id: current.id, enabled: !current.isEnabled }) }}>{institutionSubjects.find((s) => s.subjectCatalogItemId === subject.id)?.isEnabled ? 'Deshabilitar' : 'Habilitar'}</button> : <button className="primary-button" onClick={() => subjectEnable.mutate({ catalogId: subject.id, name: subject.name })}>Habilitar</button>}</td></tr> })}</tbody></table></div> : <div className="students-empty"><strong>El catálogo global está vacío</strong></div>}
            </section>
            <section className="students-list-panel"><div className="students-list-toolbar"><div><h2>Asignaturas institucionales</h2><p>{institutionSubjects.length} asignaturas vinculadas a esta institución</p></div></div>
              {institutionSubjects.length ? <div className="students-table-wrap"><table className="students-table"><thead><tr><th>Nombre visible</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>{institutionSubjects.map((subject) => <tr key={subject.id}><td>{subject.displayName}</td><td>{subject.isEnabled ? 'Habilitada' : 'Deshabilitada'}</td><td><button onClick={() => { const name = window.prompt('Nombre visible para esta institución', subject.displayName); if (name?.trim()) subjectRename.mutate({ id: subject.id, name: name.trim() }) }}>Renombrar</button></td></tr>)}</tbody></table></div> : <div className="students-empty"><strong>No has habilitado asignaturas</strong></div>}
            </section>
            <section className="students-form-panel"><div className="students-form-heading"><div><h2>Solicitar nueva asignatura</h2><p>Si no existe en el catálogo global, puedes solicitar su incorporación. La solicitud requiere revisión.</p></div></div>
              <form className="students-form" onSubmit={(event) => { event.preventDefault(); const data = new FormData(event.currentTarget); subjectRequest.mutate({ name: String(data.get('proposedName')).trim(), description: String(data.get('description')).trim() || null }); event.currentTarget.reset() }}><label>Nombre propuesto<input name="proposedName" required maxLength={150} /></label><label>Descripción<input name="description" maxLength={500} /></label><button className="primary-button" disabled={subjectRequest.isPending}>Enviar solicitud</button></form>
            </section>
          </>}
        </>
      )}
    </div>
  )
}
