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

const ownerProtectedPermissions = new Set([
  'institution.members.read', 'institution.members.manage', 'institution.settings.manage', 'roles.read', 'roles.manage', 'audit.read',
])
const learnerRestrictedPermissions = new Set([
  'students.read', 'students.manage', 'teachers.read', 'teachers.manage', 'courses.read', 'courses.manage',
  'enrollments.read', 'enrollments.manage', 'attendance.read', 'attendance.manage', 'grades.read', 'grades.manage',
  'institution.members.read', 'institution.members.manage', 'roles.read', 'roles.manage', 'audit.read',
])
const teacherRestrictedPermissions = new Set([
  'students.read', 'students.manage', 'teachers.read', 'teachers.manage', 'enrollments.read', 'enrollments.manage',
  'attendance.read', 'attendance.manage', 'grades.read', 'grades.manage', 'institution.members.read',
  'institution.members.manage', 'roles.read', 'roles.manage', 'audit.read',
])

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

  const activePermissions = selectedPermissions ?? rolePermissionsQuery.data ?? []
  const permissionsMutation = useMutation({
    mutationFn: () => replaceRolePermissions(institutionId, selectedRole!.id, activePermissions),
    onSuccess: async () => {
      await refresh()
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
                <td><strong>{role.name}</strong>{role.description && <div className="academic-description">{role.description}</div>}</td>
                <td>{role.isSystem ? 'Estándar del sistema' : 'Personalizado'}</td>
                <td><div className="student-row-actions">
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
              <legend>{category}</legend>
              {permissions?.map(permission => {
                const isInstitutionSettingsPermission = permission.code === 'institution.settings.manage'
                const isLocked = (selectedRole.name === 'Owner' && ownerProtectedPermissions.has(permission.code))
                  || (selectedRole.name === 'Admin' && isInstitutionSettingsPermission)
                  || (['Student', 'Guardian'].includes(selectedRole.name) && learnerRestrictedPermissions.has(permission.code))
                  || (selectedRole.name === 'Teacher' && teacherRestrictedPermissions.has(permission.code))
                return <label className="institution-role-option" key={permission.code}>
                  <input type="checkbox" checked={activePermissions.includes(permission.code)
                    || (['Owner', 'Admin'].includes(selectedRole.name) && isInstitutionSettingsPermission)}
                    disabled={permissionsMutation.isPending || isLocked}
                    onChange={event => setSelectedPermissions(current => {
                      const currentPermissions = current ?? rolePermissionsQuery.data ?? []
                      return event.target.checked
                        ? [...currentPermissions, permission.code]
                        : currentPermissions.filter(code => code !== permission.code)
                    })} />
                  <span><strong>{permission.name}</strong><small>{permission.description || permission.code}</small></span>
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
