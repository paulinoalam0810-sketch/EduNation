import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { BookOpen, Building2, CalendarDays, Save, ShieldCheck, Users } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../app/auth-context'
import { getInstitutionProfile, updateInstitutionProfile, type InstitutionProfile, type UpdateInstitutionProfileInput } from './institution-settings-api'

const emptyForm: UpdateInstitutionProfileInput = {
  name: '', contactEmail: '', phone: '', website: '', address: '', city: '', province: '', country: '',
}

function toForm(profile: InstitutionProfile): UpdateInstitutionProfileInput {
  return {
    name: profile.name,
    contactEmail: profile.contactEmail ?? '',
    phone: profile.phone ?? '',
    website: profile.website ?? '',
    address: profile.address ?? '',
    city: profile.city ?? '',
    province: profile.province ?? '',
    country: profile.country ?? '',
  }
}

export function InstitutionSettingsPage() {
  const { user } = useAuth()
  const institutionId = user?.institutionId ?? ''
  const queryClient = useQueryClient()
  const [formOverride, setFormOverride] = useState<UpdateInstitutionProfileInput | null>(null)
  const [message, setMessage] = useState('')

  const profileQuery = useQuery({
    queryKey: ['institution-profile', institutionId],
    queryFn: () => getInstitutionProfile(institutionId),
    enabled: Boolean(institutionId),
  })

  const form = formOverride ?? (profileQuery.data ? toForm(profileQuery.data) : emptyForm)

  const updateMutation = useMutation({
    mutationFn: () => updateInstitutionProfile(institutionId, {
      ...form,
      name: form.name.trim(),
      contactEmail: form.contactEmail?.trim() || null,
      phone: form.phone?.trim() || null,
      website: form.website?.trim() || null,
      address: form.address?.trim() || null,
      city: form.city?.trim() || null,
      province: form.province?.trim() || null,
      country: form.country?.trim() || null,
    }),
    onSuccess: async updated => {
      setFormOverride(toForm(updated))
      queryClient.setQueryData(['institution-profile', institutionId], updated)
      await queryClient.invalidateQueries({ queryKey: ['institution-profile', institutionId] })
      setMessage('La información institucional se guardó correctamente.')
    },
  })

  function updateField(field: keyof UpdateInstitutionProfileInput, value: string) {
    setFormOverride(current => ({ ...(current ?? form), [field]: value }))
    setMessage('')
  }

  if (!institutionId) {
    return <div className="students-page"><section className="students-state">Selecciona una institución para consultar su configuración.</section></div>
  }

  const profile = profileQuery.data

  return (
    <div className="students-page">
      <section className="students-heading">
        <div>
          <p className="eyebrow">ADMINISTRACIÓN INSTITUCIONAL</p>
          <h1>Configuración</h1>
          <p className="students-subtitle">Mantén actualizados los datos generales y de contacto de tu institución.</p>
        </div>
      </section>

      {profileQuery.isPending && <div className="students-state">Cargando información institucional…</div>}
      {profileQuery.isError && <p className="students-error" role="alert">{profileQuery.error.message}</p>}

      {profile && <>
        <section className="students-form-panel institution-profile-panel">
          <div className="students-form-heading">
            <div><h2>{profile.name}</h2><p>Información general de la institución</p></div>
            <span className={'student-status ' + (profile.isActive ? 'student-status-active' : '')}>{profile.isActive ? 'Activa' : 'Inactiva'}</span>
          </div>
          <div className="institution-profile-grid">
            <div><span>Código institucional</span><strong>{profile.code}</strong></div>
            <div><span>Fecha de registro</span><strong><CalendarDays size={15} />{new Intl.DateTimeFormat('es-DO', { dateStyle: 'long' }).format(new Date(profile.createdAt))}</strong></div>
          </div>
          <p className="institution-note"><Building2 size={15} /> El código institucional es un identificador permanente y no se modifica desde esta pantalla.</p>
        </section>

        <section className="students-form-panel">
          <div className="students-form-heading">
            <div><h2>Datos generales y de contacto</h2><p>Estos datos identifican a la institución y permiten que las familias sepan cómo comunicarse con ella.</p></div>
          </div>
          <form className="students-form institution-profile-form" onSubmit={event => {
            event.preventDefault()
            setMessage('')
            updateMutation.mutate()
          }}>
            <label>Nombre de la institución
              <input value={form.name} onChange={event => updateField('name', event.target.value)} required maxLength={150} />
            </label>
            <label>Correo institucional
              <input type="email" value={form.contactEmail ?? ''} onChange={event => updateField('contactEmail', event.target.value)} maxLength={254} placeholder="contacto@institucion.edu" />
            </label>
            <label>Teléfono
              <input type="tel" value={form.phone ?? ''} onChange={event => updateField('phone', event.target.value)} maxLength={30} placeholder="+1 809 000 0000" />
            </label>
            <label>Sitio web
              <input type="url" value={form.website ?? ''} onChange={event => updateField('website', event.target.value)} maxLength={200} placeholder="https://www.institucion.edu" />
            </label>
            <label className="institution-profile-address">Dirección
              <input value={form.address ?? ''} onChange={event => updateField('address', event.target.value)} maxLength={250} />
            </label>
            <label>Ciudad
              <input value={form.city ?? ''} onChange={event => updateField('city', event.target.value)} maxLength={100} />
            </label>
            <label>Provincia / Estado
              <input value={form.province ?? ''} onChange={event => updateField('province', event.target.value)} maxLength={100} />
            </label>
            <label>País
              <input value={form.country ?? ''} onChange={event => updateField('country', event.target.value)} maxLength={100} />
            </label>
            {message && <p className="students-success institution-profile-message" role="status">{message}</p>}
            {updateMutation.isError && <p className="students-error institution-profile-message" role="alert">{updateMutation.error.message}</p>}
            <div className="students-form-actions institution-profile-actions">
              <button className="primary-button" type="submit" disabled={updateMutation.isPending || !form.name.trim()}>
                <Save size={16} /> {updateMutation.isPending ? 'Guardando…' : 'Guardar cambios'}
              </button>
            </div>
          </form>
        </section>
      </>}

      <section className="students-list-panel">
        <div className="students-list-toolbar"><div><h2>Herramientas de administración</h2><p>Gestiona las áreas principales de tu institución.</p></div></div>
        <div className="institution-settings-links">
          <Link to="/academics/settings"><BookOpen size={20} /><span><strong>Estructura académica</strong><small>Campus, niveles educativos, grados y asignaturas.</small></span></Link>
          <Link to="/institution/members"><Users size={20} /><span><strong>Miembros y accesos</strong><small>Invitaciones, miembros, asignaciones y titularidad.</small></span></Link>
          <Link to="/institution/roles"><ShieldCheck size={20} /><span><strong>Roles y permisos</strong><small>Crea perfiles institucionales y configura sus permisos.</small></span></Link>
        </div>
      </section>
    </div>
  )
}
