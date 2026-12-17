import { useState } from 'react'
import { ArrowRight, GraduationCap, ShieldCheck } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../../app/auth-context'
import { apiRequest, type InstitutionOption, type LoginResult } from '../../services/api'

type MfaSetup = { sharedKey: string; authenticatorUri: string }
type MfaEnabled = { recoveryCodes: string[] }

export function LoginPage() {
  const navigate = useNavigate()
  const { signIn, completeLogin } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [twoFactorCode, setTwoFactorCode] = useState('')
  const [recoveryCode, setRecoveryCode] = useState('')
  const [institutions, setInstitutions] = useState<InstitutionOption[]>([])
  const [selectedInstitution, setSelectedInstitution] = useState('')
  const [mfaSetup, setMfaSetup] = useState<MfaSetup | null>(null)
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>([])
  const [step, setStep] = useState<'credentials' | 'mfa' | 'institution' | 'setup' | 'recovery'>('credentials')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function submitLogin(institutionId?: string) {
    setBusy(true)
    setError('')
    try {
      const result = await signIn(email, password, {
        institutionId,
        twoFactorCode: twoFactorCode || undefined,
        recoveryCode: recoveryCode || undefined,
      })
      await handleLoginResult(result)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'No se pudo iniciar sesión.')
    } finally {
      setBusy(false)
    }
  }

  async function handleLoginResult(result: LoginResult) {
    if (result.requiresMfaSetup) {
      const setup = await apiRequest<MfaSetup>('/auth/mfa/setup', {
        method: 'POST',
        headers: selectedInstitution ? { 'X-Institution-Id': selectedInstitution } : undefined,
        body: JSON.stringify({ email, password }),
      }, false)
      setMfaSetup(setup)
      setStep('setup')
      return
    }
    if (result.requiresMfa) {
      setStep('mfa')
      return
    }
    if (result.requiresInstitutionSelection) {
      setInstitutions(result.institutions ?? [])
      if (recoveryCode) {
        setRecoveryCode('')
        setTwoFactorCode('')
        setError('Para terminar la selección después de usar un código de recuperación, introduce un código nuevo de tu aplicación autenticadora.')
      }
      setStep('institution')
      return
    }
    await completeLogin(result)
    navigate('/', { replace: true })
  }

  async function enableMfa() {
    setBusy(true)
    setError('')
    try {
      const result = await apiRequest<MfaEnabled>('/auth/mfa/enable', {
        method: 'POST',
        headers: selectedInstitution ? { 'X-Institution-Id': selectedInstitution } : undefined,
        body: JSON.stringify({ email, password, code: twoFactorCode }),
      }, false)
      setRecoveryCodes(result.recoveryCodes)
      setStep('recovery')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'No se pudo activar MFA.')
    } finally {
      setBusy(false)
    }
  }

  async function finishRecovery() {
    setBusy(true)
    setError('')
    try {
      await submitLogin(selectedInstitution || undefined)
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <a className="skip-link" href="#main-content">Saltar al contenido principal</a>
      <main className="auth-page" id="main-content" tabIndex={-1}>
      <section className="auth-brand-panel">
        <div className="auth-brand"><span className="auth-brand-mark"><GraduationCap size={25} /></span><strong>EduNation</strong></div>
        <div className="auth-brand-message">
          <span className="auth-kicker">GESTIÓN EDUCATIVA INTEGRAL</span>
          <h1>Una mejor forma de impulsar la educación.</h1>
          <p>Conecta la gestión académica, las personas y los procesos de tu institución en un solo lugar.</p>
        </div>
        <div className="auth-brand-foot"><ShieldCheck size={16} /> Acceso protegido para tu comunidad educativa</div>
      </section>

      <section className="auth-form-panel">
        <div className="auth-form-wrap">
          <div className="auth-mobile-brand"><GraduationCap size={23} /><strong>EduNation</strong></div>
          <span className="auth-kicker">PORTAL INSTITUCIONAL</span>
          <h2>{step === 'institution' ? 'Elige tu institución' : step === 'setup' ? 'Protege tu cuenta' : step === 'recovery' ? 'Guarda tus códigos' : 'Bienvenido de nuevo'}</h2>
          <p className="auth-description">
            {step === 'institution' ? 'Selecciona dónde deseas trabajar en esta sesión.' :
              step === 'setup' ? 'La autenticación de dos factores es obligatoria para cuentas con permisos sensibles.' :
              step === 'recovery' ? 'Guarda estos códigos en un lugar seguro. Solo se mostrarán ahora.' :
              'Ingresa tus credenciales para acceder a EduNation.'}
          </p>

          {error && <div className="auth-error" role="alert">{error}</div>}

          {step === 'credentials' || step === 'mfa' ? (
            <form className="auth-form" onSubmit={(event) => { event.preventDefault(); void submitLogin(step === 'mfa' ? selectedInstitution || undefined : undefined) }}>
              <label>Correo electrónico<input type="email" name="email" autoComplete="username" spellCheck={false} required value={email} onChange={(event) => setEmail(event.target.value)} placeholder="nombre@institucion.edu" /></label>
              <label>Contraseña<input type="password" name="password" autoComplete="current-password" required value={password} onChange={(event) => setPassword(event.target.value)} placeholder="Tu contraseña" /></label>
              {step === 'mfa' && <>
                <label>Código de autenticación<input inputMode="numeric" autoComplete="one-time-code" value={twoFactorCode} onChange={(event) => setTwoFactorCode(event.target.value)} placeholder="Código de 6 dígitos" /></label>
                <label>Código de recuperación (alternativo)<input value={recoveryCode} onChange={(event) => setRecoveryCode(event.target.value)} placeholder="Código de recuperación" /></label>
              </>}
              <button className="auth-submit" disabled={busy}>{busy ? 'Verificando...' : 'Iniciar sesión'} <ArrowRight size={17} /></button>
            </form>
          ) : null}

          {step === 'institution' && (
            <div className="auth-form">
              <label>Institución
                <select value={selectedInstitution} onChange={(event) => setSelectedInstitution(event.target.value)} required>
                  <option value="">Selecciona una institución</option>
                  {institutions.map((item) => <option key={item.institutionId} value={item.institutionId}>{item.name} ({item.code})</option>)}
                </select>
              </label>
              <button className="auth-submit" disabled={busy || !selectedInstitution} onClick={() => void submitLogin(selectedInstitution)}>Continuar <ArrowRight size={17} /></button>
              <button className="auth-back" onClick={() => { setStep('credentials'); setError('') }}>Volver</button>
            </div>
          )}

          {step === 'setup' && mfaSetup && (
            <div className="auth-form">
              <div className="mfa-instructions">Agrega esta clave en Google Authenticator, Microsoft Authenticator o una aplicación compatible.</div>
              <label>Clave de configuración<input readOnly value={mfaSetup.sharedKey} /></label>
              <a className="auth-text-link" href={mfaSetup.authenticatorUri}>Abrir aplicación de autenticación</a>
              <label>Código de verificación<input inputMode="numeric" value={twoFactorCode} onChange={(event) => setTwoFactorCode(event.target.value)} placeholder="Código de 6 dígitos" /></label>
              <button className="auth-submit" disabled={busy || twoFactorCode.length < 6} onClick={() => void enableMfa()}>Activar protección <ShieldCheck size={17} /></button>
            </div>
          )}

          {step === 'recovery' && (
            <div className="auth-form">
              <div className="recovery-codes">{recoveryCodes.map((code) => <code key={code}>{code}</code>)}</div>
              <label>Código actual de tu aplicación autenticadora
                <input inputMode="numeric" autoComplete="one-time-code" value={twoFactorCode} onChange={(event) => setTwoFactorCode(event.target.value)} placeholder="Código de 6 dígitos" />
              </label>
              <button className="auth-submit" disabled={busy || twoFactorCode.length < 6} onClick={() => void finishRecovery()}>Continuar al acceso <ArrowRight size={17} /></button>
            </div>
          )}

          {step === 'credentials' && <div className="auth-bottom-note"><Link to="/forgot-password">¿Olvidaste tu contraseña?</Link><span> · </span>¿Problemas para acceder? Contacta al administrador de tu institución.</div>}
          <div className="auth-copyright">© 2026 EduNation · Gestión educativa inteligente</div>
        </div>
      </section>
      </main>
    </>
  )
}
