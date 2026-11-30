import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'

type FlowStatus = { message: string; error: string; done: boolean }

function FlowShell({ title, description, children }: { title: string; description: string; children: React.ReactNode }) {
  return (
    <main className="auth-page">
      <section className="auth-brand-panel">
        <div className="auth-brand"><span className="auth-brand-mark">E</span><strong>EduNation</strong></div>
        <div className="auth-brand-message"><span className="auth-kicker">GESTIÓN EDUCATIVA INTEGRAL</span><h1>Tu comunidad educativa, conectada.</h1><p>Acceso seguro a las herramientas de tu institución.</p></div>
        <div className="auth-brand-foot">Acceso protegido para tu comunidad educativa</div>
      </section>
      <section className="auth-form-panel">
        <div className="auth-form-wrap">
          <span className="auth-kicker">PORTAL INSTITUCIONAL</span>
          <h2>{title}</h2>
          <p className="auth-description">{description}</p>
          {children}
          <div className="auth-copyright"><Link to="/login">Volver al inicio de sesión</Link></div>
        </div>
      </section>
    </main>
  )
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [status, setStatus] = useState<FlowStatus>({ message: '', error: '', done: false })
  const [busy, setBusy] = useState(false)

  async function submit(event: React.FormEvent) {
    event.preventDefault()
    setBusy(true)
    setStatus({ message: '', error: '', done: false })
    try {
      const response = await fetch('/api/auth/password/forgot', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email }), credentials: 'include',
      })
      if (!response.ok) throw new Error('No fue posible procesar la solicitud.')
      const body = await response.json() as { message?: string }
      setStatus({ message: body.message ?? 'Si la cuenta existe, recibirás instrucciones.', error: '', done: true })
    } catch (cause) {
      setStatus({ message: '', error: cause instanceof Error ? cause.message : 'Ocurrió un error.', done: false })
    } finally { setBusy(false) }
  }

  return <FlowShell title="Recuperar contraseña" description="Te enviaremos instrucciones si el correo corresponde a una cuenta confirmada.">
    <form className="auth-form" onSubmit={(event) => void submit(event)}>
      <label>Correo electrónico<input type="email" required value={email} onChange={event => setEmail(event.target.value)} /></label>
      {status.message && <div className="auth-success" role="status">{status.message}</div>}
      {status.error && <div className="auth-error" role="alert">{status.error}</div>}
      <button className="auth-submit" disabled={busy}>{busy ? 'Enviando...' : 'Enviar instrucciones'}</button>
    </form>
  </FlowShell>
}

export function ConfirmEmailPage() {
  const [status, setStatus] = useState<FlowStatus>(() => {
    const params = new URLSearchParams(window.location.hash.slice(1))
    return params.get('userId') && params.get('token')
      ? { message: 'Verificando el enlace...', error: '', done: false }
      : { message: '', error: 'El enlace de confirmación está incompleto.', done: false }
  })

  useEffect(() => {
    const params = new URLSearchParams(window.location.hash.slice(1))
    const userId = params.get('userId')
    const token = params.get('token')
    if (!userId || !token) return
    void fetch('/api/auth/email/confirm', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ userId, token }), credentials: 'include',
    }).then(response => {
      if (!response.ok) throw new Error('El enlace no es válido o ha expirado.')
      setStatus({ message: 'Tu correo electrónico ha sido confirmado. Ya puedes iniciar sesión.', error: '', done: true })
    }).catch(cause => setStatus({ message: '', error: cause instanceof Error ? cause.message : 'No se pudo confirmar el correo.', done: false }))
  }, [])

  return <FlowShell title="Confirmación de correo" description="Estamos validando la dirección de correo asociada a tu cuenta.">
    {status.message && <div className="auth-success" role="status">{status.message}</div>}
    {status.error && <div className="auth-error" role="alert">{status.error}</div>}
  </FlowShell>
}

export function ResetPasswordPage() {
  const params = new URLSearchParams(window.location.hash.slice(1))
  const email = params.get('email') ?? ''
  const token = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [status, setStatus] = useState<FlowStatus>({ message: '', error: '', done: false })
  const [busy, setBusy] = useState(false)

  async function submit(event: React.FormEvent) {
    event.preventDefault()
    setBusy(true)
    setStatus({ message: '', error: '', done: false })
    try {
      const response = await fetch('/api/auth/password/reset', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, token, newPassword: password }), credentials: 'include',
      })
      if (!response.ok) {
        const body = await response.json().catch(() => ({})) as { error?: string }
        throw new Error(body.error ?? 'El enlace no es válido o la contraseña no cumple los requisitos.')
      }
      setStatus({ message: 'Tu contraseña fue actualizada. Ya puedes iniciar sesión.', error: '', done: true })
    } catch (cause) {
      setStatus({ message: '', error: cause instanceof Error ? cause.message : 'No se pudo cambiar la contraseña.', done: false })
    } finally { setBusy(false) }
  }

  return <FlowShell title="Crear nueva contraseña" description="Elige una contraseña segura para tu cuenta.">
    {!email || !token ? <div className="auth-error">El enlace de recuperación está incompleto.</div> : (
      <form className="auth-form" onSubmit={(event) => void submit(event)}>
        <label>Nueva contraseña<input type="password" minLength={12} required value={password} onChange={event => setPassword(event.target.value)} /></label>
        {status.message && <div className="auth-success" role="status">{status.message}</div>}
        {status.error && <div className="auth-error" role="alert">{status.error}</div>}
        <button className="auth-submit" disabled={busy}>{busy ? 'Actualizando...' : 'Actualizar contraseña'}</button>
      </form>
    )}
  </FlowShell>
}

export function AcceptInvitationPage() {
  const params = new URLSearchParams(window.location.hash.slice(1))
  const institutionId = params.get('institutionId') ?? ''
  const token = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [status, setStatus] = useState<FlowStatus>({ message: '', error: '', done: false })
  const [busy, setBusy] = useState(false)

  async function submit(event: React.FormEvent) {
    event.preventDefault()
    setBusy(true)
    setStatus({ message: '', error: '', done: false })
    try {
      const response = await fetch(`/api/invitations/accept?institutionId=${encodeURIComponent(institutionId)}`, {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ token, password: password || null }), credentials: 'include',
      })
      if (!response.ok) {
        const body = await response.json().catch(() => ({})) as { error?: string }
        throw new Error(body.error ?? 'La invitación no es válida o ha expirado.')
      }
      setStatus({ message: 'Invitación aceptada. Ya puedes iniciar sesión con tu cuenta.', error: '', done: true })
    } catch (cause) {
      setStatus({ message: '', error: cause instanceof Error ? cause.message : 'No se pudo aceptar la invitación.', done: false })
    } finally { setBusy(false) }
  }

  return <FlowShell title="Aceptar invitación" description="Completa el proceso para unirte a tu institución en EduNation.">
    {!institutionId || !token ? <div className="auth-error">El enlace de invitación está incompleto.</div> : (
      <form className="auth-form" onSubmit={(event) => void submit(event)}>
        <label>Contraseña (solo si es una cuenta nueva)<input type="password" minLength={12} value={password} onChange={event => setPassword(event.target.value)} /></label>
        {status.message && <div className="auth-success" role="status">{status.message}</div>}
        {status.error && <div className="auth-error" role="alert">{status.error}</div>}
        <button className="auth-submit" disabled={busy}>{busy ? 'Procesando...' : 'Aceptar invitación'}</button>
      </form>
    )}
  </FlowShell>
}
