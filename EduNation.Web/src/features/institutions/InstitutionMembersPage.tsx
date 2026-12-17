import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AlertCircle, Check, Clock3, MailPlus, Search, ShieldCheck, UserRoundCog, UserX, X } from 'lucide-react'
import { useAuth } from '../../app/auth-context'
import { canManageInstitutionMembers } from './institution-member-access'
import {
  changeInstitutionMemberStatus,
  createInstitutionInvitation,
  getInstitutionInvitations,
  getInstitutionMembers,
  getInstitutionRoles,
  replaceInstitutionMemberRoles,
  transferInstitutionOwnership,
  revokeInstitutionInvitation,
  type InstitutionMember,
} from './institution-members-api'

function formatDate(value: string) {
  return new Intl.DateTimeFormat('es-DO', { dateStyle: 'medium' }).format(new Date(value))
}

function statusLabel(status: string, feminine = false) {
  if (status === 'Active') return 'Activo'
  if (status === 'Suspended') return 'Suspendido'
  if (status === 'Revoked') return feminine ? 'Revocada' : 'Revocado'
  if (status === 'Accepted') return 'Aceptada'
  if (status === 'Expired') return 'Expirada'
  if (status === 'Pending') return 'Pendiente'
  return status
}

export function InstitutionMembersPage() {
  const { user } = useAuth()
  const institutionId = user?.institutionId ?? ''
  const queryClient = useQueryClient()
  const isSuperAdmin = user?.roles.includes('SuperAdmin') ?? false
  const canManage = canManageInstitutionMembers(user)

  const [search, setSearch] = useState('')
  const [invitationEmail, setInvitationEmail] = useState('')
  const [invitationRoleId, setInvitationRoleId] = useState('')
  const [selectedMember, setSelectedMember] = useState<InstitutionMember | null>(null)
  const [selectedRoleIds, setSelectedRoleIds] = useState<string[]>([])
  const [ownershipTargetId, setOwnershipTargetId] = useState('')
  const [successMessage, setSuccessMessage] = useState('')

  const membersQuery = useQuery({
    queryKey: ['institution-members', institutionId],
    queryFn: () => getInstitutionMembers(institutionId),
    enabled: Boolean(institutionId),
  })
  const rolesQuery = useQuery({
    queryKey: ['institution-roles', institutionId],
    queryFn: () => getInstitutionRoles(institutionId),
    enabled: Boolean(institutionId),
  })
  const invitationsQuery = useQuery({
    queryKey: ['institution-invitations', institutionId],
    queryFn: () => getInstitutionInvitations(institutionId),
    enabled: Boolean(institutionId),
  })

  const visibleMembers = useMemo(() => {
    const term = search.trim().toLocaleLowerCase()
    return (membersQuery.data ?? []).filter(member =>
      !term || member.email.toLocaleLowerCase().includes(term)
      || member.roles.join(' ').toLocaleLowerCase().includes(term)
      || member.userId.toLocaleLowerCase().includes(term))
  }, [membersQuery.data, search])

  const refresh = async () => {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['institution-members', institutionId] }),
      queryClient.invalidateQueries({ queryKey: ['institution-invitations', institutionId] }),
    ])
  }

  const inviteMutation = useMutation({
    mutationFn: () => createInstitutionInvitation(institutionId, {
      email: invitationEmail.trim(),
      roleId: invitationRoleId,
    }),
    onSuccess: async result => {
      setInvitationEmail('')
      setInvitationRoleId('')
      setSuccessMessage(result.emailDelivered
        ? `Invitación enviada a ${result.email}.`
        : result.emailQueued
          ? `Invitación creada para ${result.email}; el correo quedó en cola de envío.`
          : `Invitación creada para ${result.email}, pero el correo no fue enviado.`)
      await refresh()
    },
  })

  const rolesMutation = useMutation({
    mutationFn: () => {
      if (!selectedMember) throw new Error('Selecciona un miembro.')
      return replaceInstitutionMemberRoles(institutionId, selectedMember.userId, selectedRoleIds)
    },
    onSuccess: async () => {
      setSuccessMessage('Los roles del miembro se actualizaron. Su sesión anterior quedó invalidada.')
      setSelectedMember(null)
      await refresh()
    },
  })

  const statusMutation = useMutation({
    mutationFn: ({ member, action }: { member: InstitutionMember; action: 'suspend' | 'reactivate' | 'revoke' }) =>
      changeInstitutionMemberStatus(institutionId, member.userId, action),
    onSuccess: async (_, variables) => {
      setSuccessMessage(
        variables.action === 'suspend' ? 'El acceso del miembro fue suspendido.'
          : variables.action === 'reactivate' ? 'El acceso del miembro fue reactivado.'
            : 'La membresía fue revocada.',
      )
      await refresh()
    },
  })

  const ownershipTransferMutation = useMutation({
    mutationFn: () => transferInstitutionOwnership(institutionId, ownershipTargetId),
    onSuccess: async () => {
      setOwnershipTargetId('')
      setSuccessMessage('La propiedad fue transferida. Tu rol anterior de Owner fue retirado y tu sesión quedó invalidada; vuelve a iniciar sesión.')
      await refresh()
    },
  })

  const revokeInvitationMutation = useMutation({
    mutationFn: (invitationId: string) => revokeInstitutionInvitation(institutionId, invitationId),
    onSuccess: async () => {
      setSuccessMessage('La invitación fue revocada y ya no puede utilizarse.')
      await refresh()
    },
  })

  const activeCount = membersQuery.data?.filter(member => member.status === 'Active').length ?? 0
  const activeOwnerCount = membersQuery.data?.filter(member => member.status === 'Active' && (member.roles.includes('Owner') || member.primaryRole === 'Owner')).length ?? 0
  const pendingCount = invitationsQuery.data?.filter(invitation => invitation.status === 'Pending').length ?? 0

  function confirmMemberAction(member: InstitutionMember, action: 'suspend' | 'reactivate' | 'revoke') {
    const prompts = {
      suspend: `¿Suspender el acceso de ${member.email}? Podrá reactivarse después.`,
      reactivate: `¿Reactivar el acceso de ${member.email}?`,
      revoke: `¿Revocar permanentemente la membresía de ${member.email}? Esta acción no se puede deshacer.`,
    }
    if (window.confirm(prompts[action])) statusMutation.mutate({ member, action })
  }

  if (!institutionId) {
    return <div className="students-state students-state-error" role="alert">Selecciona una institución para administrar sus miembros.</div>
  }

  if (!canManage) {
    return <div className="students-state students-state-error" role="alert">Tu rol no tiene permisos para administrar miembros de la institución.</div>
  }

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">ADMINISTRACIÓN INSTITUCIONAL</p>
          <h1>Miembros y accesos</h1>
          <p className="students-subtitle">Invita personas, asigna roles y controla el acceso a tu institución.</p>
        </div>
      </section>

      {successMessage && <div className="institution-success" role="status"><Check size={16} />{successMessage}<button aria-label="Cerrar aviso" onClick={() => setSuccessMessage('')}><X size={15} /></button></div>}

      {user?.institutionRole === 'Owner' && (
        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>Transferir propiedad</h2><p>El nuevo Owner recibirá el cargo y tú dejarás de ser Owner. Si no conservas otro rol, pasarás a Admin.</p></div>
            <ShieldCheck size={19} color="#4b9b8c" />
          </div>
          <form className="students-form institution-invite-form" onSubmit={event => {
            event.preventDefault()
            const target = membersQuery.data?.find(member => member.userId === ownershipTargetId)
            if (!target || !window.confirm(`¿Transferir la propiedad de la institución a ${target.email}? Tu rol Owner será retirado y se cerrarán tus sesiones.`)) return
            ownershipTransferMutation.mutate()
          }}>
            <label>Nuevo Owner
              <select required value={ownershipTargetId} onChange={event => setOwnershipTargetId(event.target.value)}>
                <option value="">Selecciona un miembro activo</option>
                {(membersQuery.data ?? []).filter(member => member.status === 'Active' && member.userId !== user?.id).map(member =>
                  <option key={member.userId} value={member.userId}>{member.email} · {member.roles.join(', ')}</option>,
                )}
              </select>
            </label>
            {ownershipTransferMutation.isError && <p className="students-error" role="alert">{ownershipTransferMutation.error.message}</p>}
            <div className="students-form-actions"><button className="primary-button" type="submit" disabled={ownershipTransferMutation.isPending || !ownershipTargetId}>{ownershipTransferMutation.isPending ? 'Transfiriendo…' : 'Transferir propiedad'}</button></div>
          </form>
        </section>
      )}

      <section className="institution-member-stats">
        <article><span>Miembros registrados</span><strong>{membersQuery.data?.length ?? '—'}</strong></article>
        <article><span>Accesos activos</span><strong>{activeCount}</strong></article>
        <article><span>Invitaciones pendientes</span><strong>{pendingCount}</strong></article>
      </section>

      <section className="students-form-panel">
        <div className="students-form-heading">
          <div><h2>Invitar a la institución</h2><p>La invitación tendrá una vigencia de siete días.</p></div>
          <MailPlus size={19} color="#4b9b8c" />
        </div>
        <form className="students-form institution-invite-form" onSubmit={event => {
          event.preventDefault()
          setSuccessMessage('')
          inviteMutation.mutate()
        }}>
          <label>Correo electrónico
            <input type="email" required maxLength={256} value={invitationEmail} onChange={event => setInvitationEmail(event.target.value)} placeholder="persona@correo.com" />
          </label>
          <label>Rol institucional
            <select required value={invitationRoleId} onChange={event => setInvitationRoleId(event.target.value)}>
              <option value="">Selecciona un rol</option>
              {(rolesQuery.data ?? []).filter(role => isSuperAdmin || role.name !== 'Owner').map(role =>
                <option key={role.id} value={role.id}>{role.name}</option>,
              )}
            </select>
          </label>
          {(inviteMutation.isError) && <p className="students-error" role="alert"><AlertCircle size={16} />{inviteMutation.error.message}</p>}
          <div className="students-form-actions"><button className="primary-button" type="submit" disabled={inviteMutation.isPending || !invitationRoleId}>{inviteMutation.isPending ? 'Creando invitación…' : 'Crear invitación'}</button></div>
        </form>
        <p className="institution-note"><Clock3 size={14} />La invitación se envía por correo cuando el servicio de correo está configurado. El sistema no muestra ni almacena el enlace en esta pantalla.</p>
      </section>

      <section className="students-list-panel">
        <div className="students-list-toolbar">
          <div><h2>Miembros de la institución</h2><p>{membersQuery.data ? `${membersQuery.data.length} cuentas asociadas` : 'Personas con acceso institucional'}</p></div>
          <label className="students-search"><Search size={17} /><input value={search} onChange={event => setSearch(event.target.value)} placeholder="Buscar por correo o rol…" aria-label="Buscar miembros" /></label>
        </div>
        {membersQuery.isPending ? <div className="students-state">Cargando miembros…</div>
          : membersQuery.isError ? <div className="students-state students-state-error" role="alert">{membersQuery.error.message}</div>
            : visibleMembers.length ? (
              <div className="students-table-wrap">
                <table className="students-table institution-members-table">
                  <thead><tr><th>Cuenta</th><th>Roles</th><th>Estado</th><th>Desde</th><th>Acciones</th></tr></thead>
                  <tbody>{visibleMembers.map(member => (
                    <tr key={member.userId}>
                      <td data-label="Cuenta"><div className="student-name-cell"><span>{member.email.slice(0, 1).toUpperCase()}</span><strong>{member.email}</strong></div></td>
                      <td data-label="Roles">{member.roles.length ? member.roles.join(', ') : member.primaryRole}</td>
                      <td data-label="Estado"><span className={member.status === 'Active' ? 'student-status student-status-active' : 'student-status'}>{statusLabel(member.status)}</span></td>
                      <td data-label="Desde">{formatDate(member.createdAt)}</td>
                      <td data-label="Acciones"><div className="student-row-actions">
                        <button aria-label={`Administrar roles de ${member.email}`} title="Administrar roles" disabled={member.status !== 'Active' || rolesQuery.isPending} onClick={() => { setSuccessMessage(''); const currentRole = (rolesQuery.data ?? []).find(role => role.name === member.primaryRole) ?? (rolesQuery.data ?? []).find(role => member.roles.includes(role.name)); setSelectedRoleIds(currentRole ? [currentRole.id] : []); setSelectedMember(member) }}><ShieldCheck size={15} /></button>
                        {member.status === 'Active' && <button aria-label={`Suspender ${member.email}`} title="Suspender acceso" disabled={statusMutation.isPending} onClick={() => confirmMemberAction(member, 'suspend')}><UserX size={15} /></button>}
                        {member.status === 'Suspended' && <button aria-label={`Reactivar ${member.email}`} title="Reactivar acceso" disabled={statusMutation.isPending} onClick={() => confirmMemberAction(member, 'reactivate')}><Check size={15} /></button>}
                        {member.status !== 'Revoked' && <button aria-label={`Revocar ${member.email}`} title="Revocar membresía" disabled={statusMutation.isPending} onClick={() => confirmMemberAction(member, 'revoke')}><X size={15} /></button>}
                      </div></td>
                    </tr>
                  ))}</tbody>
                </table>
              </div>
            ) : <div className="students-empty"><div><UserRoundCog size={23} /></div><strong>No hay miembros para mostrar</strong><p>Prueba con otro término de búsqueda o invita a una persona.</p></div>}
        {statusMutation.isError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}>{statusMutation.error.message}</p>}
      </section>

      <section className="students-list-panel">
        <div className="students-list-toolbar"><div><h2>Invitaciones</h2><p>Últimas 100 invitaciones de esta institución.</p></div></div>
        {invitationsQuery.isPending ? <div className="students-state">Cargando invitaciones…</div>
          : invitationsQuery.isError ? <div className="students-state students-state-error" role="alert">{invitationsQuery.error.message}</div>
            : invitationsQuery.data?.length ? (
              <div className="students-table-wrap">
                <table className="students-table">
                  <thead><tr><th>Correo</th><th>Rol</th><th>Estado</th><th>Expira</th><th>Invitó</th><th>Acciones</th></tr></thead>
                  <tbody>{invitationsQuery.data.map(invitation => (
                    <tr key={invitation.id}>
                      <td data-label="Correo">{invitation.email}</td><td data-label="Rol">{invitation.roleName}</td>
                      <td data-label="Estado"><span className={invitation.status === 'Pending' ? 'student-status student-status-active' : 'student-status'}>{statusLabel(invitation.status, true)}</span></td>
                      <td data-label="Expira">{formatDate(invitation.expiresAt)}</td><td data-label="Invitó">{invitation.invitedByEmail}</td>
                      <td data-label="Acciones">{invitation.status === 'Pending' && <div className="student-row-actions"><button aria-label={`Revocar invitación a ${invitation.email}`} title="Revocar invitación" disabled={revokeInvitationMutation.isPending} onClick={() => {
                        if (window.confirm(`¿Revocar la invitación enviada a ${invitation.email}?`)) revokeInvitationMutation.mutate(invitation.id)
                      }}><X size={15} /></button></div>}</td>
                    </tr>
                  ))}</tbody>
                </table>
              </div>
            ) : <div className="students-empty"><div><MailPlus size={23} /></div><strong>No hay invitaciones</strong><p>Las invitaciones que crees aparecerán aquí.</p></div>}
        {revokeInvitationMutation.isError && <p className="students-error" role="alert" style={{ padding: '0 20px 12px' }}>{revokeInvitationMutation.error.message}</p>}
      </section>

      {selectedMember && (
        <div className="institution-modal-backdrop" role="presentation" onMouseDown={event => {
          if (event.target === event.currentTarget) setSelectedMember(null)
        }}>
          <section className="institution-role-dialog" role="dialog" aria-modal="true" aria-labelledby="member-role-title">
            <div className="students-form-heading">
              <div><h2 id="member-role-title">Roles de {selectedMember.email}</h2><p>Los cambios invalidan las sesiones que tenía abiertas.</p></div>
              <button className="students-icon-button" aria-label="Cerrar" onClick={() => setSelectedMember(null)}><X size={18} /></button>
            </div>
            {rolesQuery.isPending ? <div className="students-state">Cargando roles…</div>
              : rolesQuery.isError ? <p className="students-error" role="alert">{rolesQuery.error.message}</p>
                : <div className="institution-role-options">{rolesQuery.data?.map(role => {
                  const isSelected = selectedRoleIds.includes(role.id)
                  const isProtectedOwner = role.name === 'Owner' && !isSuperAdmin
                    && (selectedMember.userId !== user?.id || activeOwnerCount <= 1)
                  return <label key={role.id} className="institution-role-option">
                    <input type="radio" name={`member-role-${selectedMember.userId}`} checked={isSelected} disabled={isProtectedOwner} onChange={() => setSelectedRoleIds([role.id])} />
                    <span><strong>{role.name}</strong><small>{role.description || (role.isSystem ? 'Rol estándar del sistema' : 'Rol institucional')}</small></span>
                    {isProtectedOwner && <small>Protegido</small>}
                  </label>
                })}</div>}
            {rolesMutation.isError && <p className="students-error" role="alert">{rolesMutation.error.message}</p>}
            <div className="students-form-actions">
              <button className="students-secondary-button" type="button" onClick={() => setSelectedMember(null)}>Cancelar</button>
              <button className="primary-button" type="button" disabled={rolesMutation.isPending || selectedRoleIds.length !== 1 || rolesQuery.isError} onClick={() => rolesMutation.mutate()}>
                {rolesMutation.isPending ? 'Guardando…' : 'Guardar rol'}
              </button>
            </div>
          </section>
        </div>
      )}
    </div>
  )
}
