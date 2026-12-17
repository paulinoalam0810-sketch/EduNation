import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, Plus, Save, Shield, Trash2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../app/auth-context'
import { canManageInstitutionMembers } from './institution-member-access'
import {
  createInstitutionRole,
  deactivateInstitutionRole,
  getInstitutionRoles,
  getPermissionCatalog,
  getRolePermissions,
  replaceRolePermissions,
  renameInstitutionRole,
  type InstitutionRole,
} from './institution-roles-api'

// Keep these client-side restrictions in sync with InstitutionRolesController.
const ownerProtectedPermissions = new Set([
  'institution.members.read', 'institution.members.manage', 'institution.settings.manage',
  'roles.read', 'roles.manage', 'audit.read', 'documents.read', 'documents.manage',
  'privacy.manage', 'messages.read', 'messages.send',
])
const adminRequiredPermissions = new Set(['institution.settings.manage', 'privacy.manage'])
const learnerRestrictedPermissions = new Set([
  'students.read', 'students.manage', 'teachers.read', 'teachers.manage', 'courses.read', 'courses.manage',
  'enrollments.read', 'enrollments.manage', 'attendance.read', 'attendance.manage', 'grades.read', 'grades.manage',
  'academic-periods.read', 'academic-periods.manage', 'finance.read', 'finance.settings.manage',
  'finance.charges.manage', 'finance.payments.record', 'finance.adjustments.approve',
  'institution.settings.manage', 'institution.members.read', 'institution.members.manage',
  'roles.read', 'roles.manage', 'audit.read', 'documents.read', 'documents.manage', 'privacy.manage',
  'messages.read', 'messages.send',
])
const teacherRestrictedPermissions = new Set([
  'students.read', 'students.manage', 'teachers.read', 'teachers.manage', 'enrollments.read', 'enrollments.manage',
  'attendance.read', 'attendance.manage', 'grades.read', 'grades.manage', 'academic-periods.read',
  'academic-periods.manage', 'finance.read', 'finance.settings.manage', 'finance.charges.manage',
  'finance.payments.record', 'finance.adjustments.approve', 'institution.settings.manage',
  'institution.members.read', 'institution.members.manage', 'roles.read', 'roles.manage', 'audit.read',
  'documents.read', 'documents.manage', 'privacy.manage',
])
const systemRoleDescriptions: Record<string, string> = {
  Owner: 'Propietario de la institución. Conserva el control institucional y los permisos críticos.',
  Admin: 'Administra la operación institucional, los miembros, la configuración y la privacidad.',
  Coordinator: 'Coordina la operación académica y las tareas que la institución le autorice.',
  Teacher: 'Docente con acceso limitado a las funciones académicas que tenga habilitadas.',
  Student: 'Estudiante. No puede recibir permisos administrativos ni acceso académico global.',
  Guardian: 'Tutor o responsable. No puede recibir permisos administrativos ni acceso académico global.',
}
const permissionLabels: Record<string, { name: string; description: string }> = {
  'academic-periods.manage': { name: 'Gestionar períodos académicos', description: 'Crear, modificar y administrar períodos académicos.' },
  'academic-periods.read': { name: 'Consultar períodos académicos', description: 'Consultar los períodos académicos de la institución.' },
  'attendance.manage': { name: 'Gestionar asistencia', description: 'Registrar y modificar la asistencia.' },
  'attendance.read': { name: 'Consultar asistencia', description: 'Consultar los registros de asistencia.' },
  'courses.manage': { name: 'Gestionar cursos y secciones', description: 'Crear y administrar cursos y secciones.' },
  'courses.read': { name: 'Consultar cursos y secciones', description: 'Consultar la oferta académica y sus secciones.' },
  'enrollments.manage': { name: 'Gestionar matrículas', description: 'Crear y administrar matrículas.' },
  'enrollments.read': { name: 'Consultar matrículas', description: 'Consultar las matrículas de la institución.' },
  'grades.manage': { name: 'Gestionar calificaciones', description: 'Registrar y modificar calificaciones.' },
  'grades.read': { name: 'Consultar calificaciones', description: 'Consultar calificaciones de estudiantes.' },
  'students.manage': { name: 'Gestionar estudiantes', description: 'Crear, actualizar y administrar estudiantes.' },
  'students.read': { name: 'Consultar estudiantes', description: 'Consultar los expedientes de estudiantes.' },
  'teachers.manage': { name: 'Gestionar docentes', description: 'Crear, actualizar y administrar docentes.' },
  'teachers.read': { name: 'Consultar docentes', description: 'Consultar los perfiles de docentes.' },
  'messages.send': { name: 'Enviar mensajes internos', description: 'Iniciar conversaciones y enviar mensajes internos.' },
  'messages.read': { name: 'Consultar mensajería', description: 'Acceder a las conversaciones en las que participa el usuario.' },
  'documents.read': { name: 'Consultar documentos', description: 'Consultar documentos institucionales autorizados.' },
  'documents.manage': { name: 'Gestionar documentos', description: 'Cargar y eliminar lógicamente documentos institucionales.' },
  'finance.adjustments.approve': { name: 'Aprobar ajustes financieros', description: 'Autorizar descuentos, becas y exoneraciones.' },
  'finance.settings.manage': { name: 'Configurar finanzas', description: 'Configurar moneda y parámetros financieros.' },
  'finance.read': { name: 'Consultar finanzas', description: 'Consultar cargos, pagos, recibos y estados de cuenta.' },
  'finance.charges.manage': { name: 'Gestionar cargos', description: 'Crear conceptos de cobro y cargos estudiantiles.' },
  'finance.payments.record': { name: 'Registrar pagos', description: 'Registrar pagos presenciales y emitir recibos.' },
  'institution.members.manage': { name: 'Gestionar miembros', description: 'Invitar, administrar y controlar accesos de miembros.' },
  'institution.settings.manage': { name: 'Gestionar configuración institucional', description: 'Editar el perfil y los datos de contacto de la institución.' },
  'institution.members.read': { name: 'Consultar miembros', description: 'Consultar las cuentas asociadas a la institución.' },
  'privacy.manage': { name: 'Gestionar privacidad', description: 'Atender solicitudes y configurar políticas de conservación.' },
  'roles.manage': { name: 'Gestionar roles y permisos', description: 'Crear roles y administrar sus permisos.' },
  'audit.read': { name: 'Consultar auditoría', description: 'Consultar el historial de auditoría institucional.' },
  'roles.read': { name: 'Consultar roles y permisos', description: 'Consultar los roles y el catálogo de permisos.' },
}
const categoryLabels: Record<string, string> = {
  Academic: 'Académico', Communication: 'Comunicación', Institution: 'Institución',
  Security: 'Seguridad', Finance: 'Finanzas', Documentos: 'Documentos',
  Privacidad: 'Privacidad', Otros: 'Otros',
}

export function InstitutionRolesPage() {
  const { user } = useAuth()
  const institutionId = user?.institutionId ?? ''
  const canManage = canManageInstitutionMembers(user) && Boolean(institutionId)
  const queryClient = useQueryClient()
  const [selectedRole, setSelectedRole] = useState<InstitutionRole | null>(null)
  const [selectedPermissions, setSelectedPermissions] = useState<string[] | null>(null)
  const [roleName, setRoleName] = useState('')
  const [roleDescription, setRoleDescription] = useState('')
  const [editingRole, setEditingRole] = useState<InstitutionRole | null>(null)
  const [message, setMessage] = useState('')

  const rolesQuery = useQuery({
    queryKey: ['institution-roles-management', institutionId],
    queryFn: () => getInstitutionRoles(institutionId),
    enabled: Boolean(institutionId),
  })
  const permissionsQuery = useQuery({
    queryKey: ['institution-permission-catalog', institutionId],
    queryFn: () => getPermissionCatalog(institutionId),
    enabled: Boolean(institutionId),
  })
  const rolePermissionsQuery = useQuery({
    queryKey: ['institution-role-permissions', institutionId, selectedRole?.id],
    queryFn: () => getRolePermissions(institutionId, selectedRole!.id),
    enabled: Boolean(institutionId && selectedRole),
  })

  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: ['institution-roles-management', institutionId] })
    await queryClient.invalidateQueries({ queryKey: ['institution-role-permissions', institutionId] })
  }

  const createMutation = useMutation({
    mutationFn: () => createInstitutionRole(institutionId, {
      name: roleName.trim(),
      description: roleDescription.trim() || null,
    }),
    onSuccess: async () => {
      await refresh()
      setRoleName('')
      setRoleDescription('')
      setMessage('Rol creado correctamente. Ahora puedes configurar sus permisos.')
    },
  })
  const renameMutation = useMutation({
    mutationFn: () => renameInstitutionRole(institutionId, editingRole!.id, {
      name: roleName.trim(),
      description: roleDescription.trim() || null,
    }),
    onSuccess: async () => {
      await refresh()
      setEditingRole(null)
      setRoleName('')
      setRoleDescription('')
      setMessage('Rol actualizado correctamente.')
    },
  })

  const requiredPermissions = selectedRole?.name === 'Owner'
    ? ownerProtectedPermissions
    : selectedRole?.name === 'Admin' ? adminRequiredPermissions : new Set<string>()
  const activePermissions = [...new Set([...(selectedPermissions ?? rolePermissionsQuery.data ?? []), ...requiredPermissions])]
  const permissionsMutation = useMutation({
    mutationFn: () => replaceRolePermissions(institutionId, selectedRole!.id, activePermissions),
    onSuccess: async () => {
      await refresh()
      setSelectedPermissions(null)
      setMessage('Permisos guardados correctamente.')
    },
  })
  const deactivateMutation = useMutation({
    mutationFn: (roleId: string) => deactivateInstitutionRole(institutionId, roleId),
    onSuccess: async () => {
      await refresh()
      setSelectedRole(null)
      setMessage('Rol desactivado correctamente.')
    },
  })

  const groupedPermissions = useMemo(() => {
    const groups = new Map<string, typeof permissionsQuery.data>()
    for (const permission of permissionsQuery.data ?? []) {
      const category = permission.category || 'Otros'
      groups.set(category, [...(groups.get(category) ?? []), permission])
    }
    return [...groups.entries()].sort(([a], [b]) => a.localeCompare(b, 'es'))
  }, [permissionsQuery.data])

  function selectRole(role: InstitutionRole) {
    setSelectedRole(role)
    setSelectedPermissions(null)
  }

  function startEdit(role: InstitutionRole) {
    setEditingRole(role)
    setRoleName(role.name)
    setRoleDescription(role.description ?? '')
  }

  const formError = createMutation.error ?? renameMutation.error
  const pageError = rolesQuery.error ?? permissionsQuery.error ?? rolePermissionsQuery.error
    ?? formError ?? permissionsMutation.error ?? deactivateMutation.error

  if (!canManage) {
    return <div className="students-page"><section className="students-state" role="alert">Selecciona una institución y verifica que tengas permisos para administrar sus roles.</section></div>
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">ADMINISTRACIÓN INSTITUCIONAL</p>
          <h1>Roles y permisos</h1>
          <p className="students-subtitle">Define los accesos de cada perfil sin modificar los roles protegidos del sistema.</p>
        </div>
        <Link className="students-secondary-button" to="/institution/members"><ArrowLeft size={16} /> Volver a miembros</Link>
      </section>

      {message && <p className="students-success" role="status">{message}<button onClick={() => setMessage('')} aria-label="Cerrar mensaje">×</button></p>}
      {pageError && <p className="students-error" role="alert">{pageError.message}</p>}

      <section className="students-form-panel">
        <div className="students-form-heading">
          <div><h2>{editingRole ? 'Editar rol institucional' : 'Crear rol institucional'}</h2><p>Los roles del sistema están protegidos. Puedes crear perfiles adicionales según la organización de la escuela.</p></div>
        </div>
        <form className="students-form" onSubmit={event => {
          event.preventDefault()
          if (editingRole) renameMutation.mutate()
          else createMutation.mutate()
        }}>
          <label>Nombre del rol<input value={roleName} onChange={event => setRoleName(event.target.value)} required maxLength={80} placeholder="Ej. Orientador" /></label>
          <label>Descripción<input value={roleDescription} onChange={event => setRoleDescription(event.target.value)} maxLength={250} placeholder="Responsabilidades de este perfil" /></label>
          <div className="students-form-actions">
            {editingRole && <button type="button" className="students-secondary-button" onClick={() => { setEditingRole(null); setRoleName(''); setRoleDescription('') }}>Cancelar</button>}
            <button className="primary-button" disabled={!roleName.trim() || createMutation.isPending || renameMutation.isPending}>
              <Plus size={16} /> {editingRole ? 'Guardar cambios' : 'Crear rol'}
            </button>
          </div>
        </form>
      </section>

      <section className="students-list-panel">
        <div className="students-list-toolbar"><div><h2>Roles disponibles</h2><p>{rolesQuery.data?.length ?? 0} roles activos en esta institución</p></div></div>
        {rolesQuery.isPending ? <div className="students-state">Cargando roles…</div>
          : rolesQuery.data?.length ? <div className="students-table-wrap">
            <table className="students-table"><thead><tr><th>Rol</th><th>Tipo</th><th>Acciones</th></tr></thead>
              <tbody>{rolesQuery.data.map(role => <tr key={role.id}>
                <td data-label="Rol"><strong>{role.name}</strong>{(role.isSystem ? systemRoleDescriptions[role.name] : role.description) && <div className="academic-description">{role.isSystem ? systemRoleDescriptions[role.name] : role.description}</div>}</td>
                <td data-label="Tipo">{role.isSystem ? 'Estándar del sistema' : 'Personalizado'}</td>
                <td data-label="Acciones"><div className="student-row-actions institution-role-actions">
                  <button onClick={() => selectRole(role)} aria-label={'Configurar permisos de ' + role.name}><Shield size={15} /> Permisos</button>
                  {!role.isSystem && <>
                    <button onClick={() => startEdit(role)} aria-label={'Editar ' + role.name}>Editar</button>
                    <button aria-label={'Desactivar ' + role.name} onClick={() => {
                      if (window.confirm('¿Desactivar el rol ' + role.name + '? Solo se puede desactivar si no tiene usuarios asignados.')) deactivateMutation.mutate(role.id)
                    }}><Trash2 size={15} /></button>
                  </>}
                </div></td>
              </tr>)}</tbody>
            </table>
          </div> : <div className="students-empty"><strong>No hay roles disponibles.</strong></div>}
      </section>

      {selectedRole && <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>Permisos: {selectedRole.name}</h2><p>Selecciona las operaciones que podrá realizar este rol.</p></div>
          <button className="students-secondary-button" onClick={() => setSelectedRole(null)}>Cerrar</button>
        </div>
        {rolePermissionsQuery.isPending || permissionsQuery.isPending ? <div className="students-state">Cargando permisos…</div>
          : <div className="institution-permission-groups">
            {groupedPermissions.map(([category, permissions]) => <fieldset className="institution-permission-group" key={category}>
              <legend>{categoryLabels[category] ?? category}</legend>
              {permissions?.map(permission => {
                const isLocked = requiredPermissions.has(permission.code)
                  || (selectedRole.name === 'Owner' && ownerProtectedPermissions.has(permission.code))
                  || (selectedRole.name === 'Admin' && adminRequiredPermissions.has(permission.code))
                  || (['Student', 'Guardian'].includes(selectedRole.name) && learnerRestrictedPermissions.has(permission.code))
                  || (selectedRole.name === 'Teacher' && teacherRestrictedPermissions.has(permission.code))
                return <label className="institution-role-option" key={permission.code}>
                  <input type="checkbox" checked={activePermissions.includes(permission.code)}
                    disabled={permissionsMutation.isPending || isLocked}
                    onChange={event => setSelectedPermissions(current => {
                      const currentPermissions = current ?? rolePermissionsQuery.data ?? []
                      return event.target.checked
                        ? [...currentPermissions, permission.code]
                        : currentPermissions.filter(code => code !== permission.code)
                    })} />
                  <span><strong>{permissionLabels[permission.code]?.name ?? permission.name}</strong><small>{permissionLabels[permission.code]?.description ?? permission.description ?? permission.code}</small></span>
                  <small>{isLocked ? 'Protegido por política' : permission.code}</small>
                </label>
              })}
            </fieldset>)}
            <div className="students-form-actions">
              <button className="primary-button" disabled={permissionsMutation.isPending || rolePermissionsQuery.isError}
                onClick={() => permissionsMutation.mutate()}><Save size={16} /> Guardar permisos</button>
            </div>
          </div>}
      </section>}
    </div>
  )
}
