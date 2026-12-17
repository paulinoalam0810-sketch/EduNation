import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowUpRight, BookOpen, Building2, CalendarDays, CheckCircle2, Globe2, Mail, Phone, Save, ShieldCheck, Users } from 'lucide-react'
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
    return <div className="students-page institution-settings-page"><section className="students-state">Selecciona una institución para consultar su configuración.</section></div>
  }

  const profile = profileQuery.data

  return (
    <div className="students-page institution-settings-page">
      <section className="students-heading institution-settings-heading">
        <div><p className="eyebrow">ADMINISTRACIÓN INSTITUCIONAL</p><h1>Configuración</h1><p className="students-subtitle">Administra la identidad, los datos de contacto y las herramientas de tu institución.</p></div>
        <span className="settings-heading-icon"><Building2 size={22} /></span>
      </section>

      {profileQuery.isPending && <div className="students-state">Cargando información institucional…</div>}
      {profileQuery.isError && <p className="students-error" role="alert">{profileQuery.error.message}</p>}

      {profile && <>
        <section className="students-form-panel institution-profile-panel">
          <div className="institution-profile-banner">
            <span className="institution-profile-avatar"><Building2 size={24} /></span>
            <div className="institution-profile-title"><span className="settings-section-kicker">PERFIL INSTITUCIONAL</span><h2>{profile.name}</h2><p>Identidad y registro de la institución en EduNation</p></div>
            <span className={'student-status ' + (profile.isActive ? 'student-status-active' : '')}>{profile.isActive ? 'Activa' : 'Inactiva'}</span>
          </div>
          <div className="institution-profile-grid">
            <div><span>Código institucional</span><strong>{profile.code}</strong></div>
            <div><span>Fecha de registro</span><strong><CalendarDays size={15} />{new Intl.DateTimeFormat('es-DO', { dateStyle: 'long' }).format(new Date(profile.createdAt))}</strong></div>
          </div>
          <p className="institution-note"><ShieldCheck size={15} /> El código institucional es un identificador permanente y no se modifica desde esta pantalla.</p>
        </section>

        <section className="students-form-panel institution-settings-form-panel">
          <div className="students-form-heading institution-settings-form-heading"><div><span className="settings-section-kicker">INFORMACIÓN PÚBLICA</span><h2>Datos generales y de contacto</h2><p>Mantén actualizada la información que identifica a tu institución y facilita la comunicación con las familias.</p></div><span className="settings-form-icon"><Building2 size={19} /></span></div>
          <form className="students-form institution-profile-form" onSubmit={event => {
            event.preventDefault()
            setMessage('')
            updateMutation.mutate()
          }}>
            <label><span>Nombre de la institución</span><input value={form.name} onChange={event => updateField('name', event.target.value)} required maxLength={150} /></label>
            <label><span>Correo institucional</span><input aria-label="Correo institucional" type="email" value={form.contactEmail ?? ''} onChange={event => updateField('contactEmail', event.target.value)} maxLength={254} placeholder="contacto@institucion.edu" /><small><Mail size={12} /> Correo de contacto oficial</small></label>
            <label><span>Teléfono</span><input aria-label="Teléfono" type="tel" value={form.phone ?? ''} onChange={event => updateField('phone', event.target.value)} maxLength={30} placeholder="+1 809 000 0000" /><small><Phone size={12} /> Línea de atención institucional</small></label>
            <label><span>Sitio web</span><input aria-label="Sitio web" type="url" value={form.website ?? ''} onChange={event => updateField('website', event.target.value)} maxLength={200} placeholder="https://www.institucion.edu" /><small><Globe2 size={12} /> Dirección web pública</small></label>
            <label className="institution-profile-address"><span>Dirección</span><input value={form.address ?? ''} onChange={event => updateField('address', event.target.value)} maxLength={250} placeholder="Calle, número y sector" /></label>
            <label><span>Ciudad</span><input value={form.city ?? ''} onChange={event => updateField('city', event.target.value)} maxLength={100} /></label>
            <label><span>Provincia / Estado</span><input value={form.province ?? ''} onChange={event => updateField('province', event.target.value)} maxLength={100} /></label>
            <label><span>País</span><input value={form.country ?? ''} onChange={event => updateField('country', event.target.value)} maxLength={100} /></label>
            {message && <p className="students-success institution-profile-message" role="status"><CheckCircle2 size={16} />{message}</p>}
            {updateMutation.isError && <p className="students-error institution-profile-message" role="alert">{updateMutation.error.message}</p>}
            <div className="students-form-actions institution-profile-actions"><button className="primary-button" type="submit" disabled={updateMutation.isPending || !form.name.trim()}><Save size={16} /> {updateMutation.isPending ? 'Guardando…' : 'Guardar cambios'}</button></div>
          </form>
        </section>
      </>}

      <section className="students-list-panel institution-tools-panel">
        <div className="students-list-toolbar"><div><span className="settings-section-kicker">ACCESOS RÁPIDOS</span><h2>Herramientas de administración</h2><p>Accede a las áreas que completan la gestión de tu institución.</p></div></div>
        <div className="institution-settings-links">
          <Link to="/academics/settings"><span className="settings-tool-icon"><BookOpen size={20} /></span><span><strong>Estructura académica</strong><small>Campus, niveles educativos, grados y asignaturas.</small></span><ArrowUpRight size={17} /></Link>
          <Link to="/institution/members"><span className="settings-tool-icon"><Users size={20} /></span><span><strong>Miembros y accesos</strong><small>Invitaciones, miembros, asignaciones y titularidad.</small></span><ArrowUpRight size={17} /></Link>
          <Link to="/institution/roles"><span className="settings-tool-icon"><ShieldCheck size={20} /></span><span><strong>Roles y permisos</strong><small>Crea perfiles institucionales y configura sus permisos.</small></span><ArrowUpRight size={17} /></Link>
        </div>
      </section>
    </div>
  )
}
