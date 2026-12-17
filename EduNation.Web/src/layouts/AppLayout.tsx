import { useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../app/auth-context'
import { canManageInstitutionMembers } from '../features/institutions/institution-member-access'
import { NotificationCenter } from '../features/notifications/NotificationCenter'
import { apiRequest, type InstitutionOption } from '../services/api'
import {
  Activity, BookOpen, CalendarDays, ChevronDown, ClipboardList, FileText, GraduationCap,
  LayoutDashboard, Menu, Search, Settings2, ShieldCheck, Users, UserRound, Wallet, X, MessageSquare, ChartNoAxesCombined,
} from 'lucide-react'

const navigation = [
  { label: 'General', items: [{ label: 'Panel principal', to: '/', icon: LayoutDashboard }] },
  {
    label: 'GESTIÓN ACADÉMICA',
    items: [
      { label: 'Estudiantes', to: '/students', icon: Users },
      { label: 'Docentes', to: '/teachers', icon: UserRound },
      { label: 'Académico', to: '/academics', icon: BookOpen },
      { label: 'Horarios', to: '/academics/schedules', icon: CalendarDays },
      { label: 'Matrículas', to: '/enrollments', icon: ClipboardList },
      { label: 'Asistencia', to: '/attendance', icon: CalendarDays },
      { label: 'Calificaciones', to: '/grades', icon: Activity },
      { label: 'Documentos', to: '/documents', icon: FileText },
    ],
  },
  { label: 'REPORTES', items: [{ label: 'Reportes académicos', to: '/reports', icon: ChartNoAxesCombined }] },
  { label: 'COMUNICACIÓN', items: [{ label: 'Mensajería', to: '/messages', icon: MessageSquare }] },
  { label: 'GESTIÓN FINANCIERA', items: [{ label: 'Finanzas · Próximamente', to: '/finance', icon: Wallet }] },
  { label: 'CUENTA', items: [{ label: 'Privacidad y datos', to: '/privacy', icon: ShieldCheck }] },
]
const routeNames: Record<string, string> = {
  '/': 'Panel principal', '/superadmin': 'Panel SuperAdmin', '/students': 'Estudiantes', '/teachers': 'Docentes',
  '/academics': 'Académico', '/academics/schedules': 'Horarios', '/enrollments': 'Matrículas', '/attendance': 'Asistencia', '/grades': 'Calificaciones', '/documents': 'Documentos', '/reports': 'Reportes académicos', '/messages': 'Mensajería', '/privacy': 'Privacidad y datos', '/finance': 'Finanzas',
  '/institution': 'Institución', '/institution/members': 'Miembros y accesos', '/institution/roles': 'Roles y permisos',
}

export function AppLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const [switcherOpen, setSwitcherOpen] = useState(false)
  const [institutions, setInstitutions] = useState<InstitutionOption[]>([])
  const [switchError, setSwitchError] = useState('')
  const [switchReason, setSwitchReason] = useState('')
  const location = useLocation()
  const navigate = useNavigate()
  const { user, signOut, switchInstitution } = useAuth()
  const personalPortal = user?.institutionRole != null
    ? ['Student', 'Teacher', 'Guardian'].includes(user.institutionRole)
    : (user?.roles.some(role => ['Student', 'Teacher', 'Guardian'].includes(role)) ?? false)
  const teacherPortal = user?.institutionRole === 'Teacher' || (!user?.institutionRole && (user?.roles.includes('Teacher') ?? false))
  const visibleNavigation = personalPortal
    ? navigation.map(group => ({ ...group, items: group.items.filter(item => item.to === '/' || item.to === '/documents' || item.to === '/privacy' || (teacherPortal && item.to === '/messages')) })).filter(group => group.items.length > 0)
    : navigation
  const pageTitle = routeNames[location.pathname] ?? 'EduNation'
  const initials = user?.email?.slice(0, 2).toUpperCase() ?? 'ED'
  const activeInstitution = institutions.find(item => item.institutionId === user?.institutionId)

  useEffect(() => {
    let active = true
    const isSuperAdmin = user?.roles.includes('SuperAdmin') ?? false
    if (isSuperAdmin && user?.institutionId) {
      return () => { active = false }
    }

    const request = isSuperAdmin
      ? apiRequest<Array<{ id: string; name: string; code: string }>>('/institutions')
          .then(items => items.map(item => ({ institutionId: item.id, name: item.name, code: item.code })))
      : apiRequest<InstitutionOption[]>('/auth/institutions')
    request.then(items => { if (active) setInstitutions(items) })
      .catch(() => { if (active) setInstitutions([]) })
    return () => { active = false }
  }, [user?.id, user?.institutionId, user?.roles])

  async function handleInstitutionSwitch(institutionId: string) {
    setSwitchError('')
    const isSuperAdmin = user?.roles.includes('SuperAdmin') ?? false
    if (isSuperAdmin && switchReason.trim().length < 10) {
      setSwitchError('Escribe un motivo de al menos 10 caracteres para acceder a otra institución.')
      return
    }
    try {
      await switchInstitution(institutionId, isSuperAdmin ? switchReason : undefined)
      setSwitchReason('')
      setSwitcherOpen(false)
    } catch (cause) {
      setSwitchError(cause instanceof Error ? cause.message : 'No se pudo cambiar de institución.')
    }
  }
  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">Saltar al contenido principal</a>
      {menuOpen && <button className="sidebar-backdrop" aria-label="Cerrar menú" onClick={() => setMenuOpen(false)} />}
      <aside className={'sidebar ' + (menuOpen ? 'sidebar-open' : '')}>
        <div className="brand">
          <div className="brand-mark"><GraduationCap size={22} strokeWidth={2.3} /></div>
          <div className="brand-copy"><span>EduNation</span><small>GESTIÓN EDUCATIVA</small></div>
          <button className="icon-button sidebar-close" aria-label="Cerrar menú" onClick={() => setMenuOpen(false)}><X size={19} /></button>
        </div>
        <div className="institution-switcher-wrap">
          <button className="institution-switcher" onClick={() => setSwitcherOpen(value => !value)} aria-expanded={switcherOpen}>
            <div className="institution-avatar">{activeInstitution?.name?.slice(0, 1).toUpperCase() ?? (user?.roles.includes('SuperAdmin') ? 'S' : 'I')}</div>
            <div className="institution-copy"><strong>{activeInstitution?.name ?? (user?.roles.includes('SuperAdmin') ? 'Acceso SuperAdmin' : 'Mi institución')}</strong><span>{user?.institutionRole ?? (user?.roles.includes('SuperAdmin') ? 'Acceso global' : 'Espacio institucional')}</span></div>
            <ChevronDown size={16} className="muted-icon" />
          </button>
          {switcherOpen && <div className="institution-menu">
            {user?.roles.includes('SuperAdmin') && (
              <label className="institution-reason-label">Motivo del acceso temporal
                <textarea rows={2} value={switchReason} onChange={event => setSwitchReason(event.target.value)} placeholder="Describe por qué necesitas acceder..." />
              </label>
            )}
            {institutions.length > 0 ? institutions.map(item => (
              <button key={item.institutionId} disabled={item.institutionId === user?.institutionId} onClick={() => void handleInstitutionSwitch(item.institutionId)}>
                <strong>{item.name}</strong><span>{item.code}</span>
              </button>
            )) : <p>No hay otras instituciones disponibles para esta cuenta.</p>}
            {switchError && <p className="institution-switch-error">{switchError}</p>}
          </div>}
        </div>
        <nav className="sidebar-nav" aria-label="Navegación principal">
          {visibleNavigation.map((group) => (
            <div className="nav-group" key={group.label}>
              {group.label !== 'General' && <p className="nav-heading">{group.label}</p>}
              {group.items.map(({ label, to, icon: Icon }) => (
                <NavLink key={to} to={to} end onClick={() => setMenuOpen(false)} className={({ isActive }) => 'nav-link ' + (isActive ? 'nav-link-active' : '')}>
                  <Icon size={18} strokeWidth={1.9} /><span>{label}</span>
                </NavLink>
              ))}
            </div>
          ))}
        </nav>
        <div className="sidebar-bottom">
          {user?.roles.includes('SuperAdmin') && !user.institutionId && <NavLink to="/superadmin" onClick={() => setMenuOpen(false)} className={({ isActive }) => 'nav-link ' + (isActive ? 'nav-link-active' : '')}>
            <ShieldCheck size={18} /><span>Panel SuperAdmin</span>
          </NavLink>}
          {canManageInstitutionMembers(user) && user?.institutionId && <NavLink to="/institution/members" onClick={() => setMenuOpen(false)} className={({ isActive }) => "nav-link " + (isActive ? "nav-link-active" : "")}>
            <Users size={18} /><span>Miembros y accesos</span>
          </NavLink>}
          {canManageInstitutionMembers(user) && user?.institutionId && <NavLink to="/institution/roles" onClick={() => setMenuOpen(false)} className={({ isActive }) => "nav-link " + (isActive ? "nav-link-active" : "")}>
            <ShieldCheck size={18} /><span>Roles y permisos</span>
          </NavLink>}
          {!personalPortal && <NavLink to="/institution" end onClick={() => setMenuOpen(false)} className={({ isActive }) => 'nav-link ' + (isActive ? 'nav-link-active' : '')}>
            <Settings2 size={18} /><span>Configuración</span>
          </NavLink>}
          <div className="sidebar-help"><div className="help-icon"><BookOpen size={17} /></div><div><strong>¿Necesitas ayuda?</strong><span>Explora la guía de EduNation</span></div></div>
          <div className="sidebar-version">EDUNATION · VERSIÓN 0.1</div>
        </div>
      </aside>
      <main className="main-area" id="main-content" tabIndex={-1}>
        <header className="topbar">
          <div className="topbar-left">
            <button className="icon-button mobile-menu" aria-label="Abrir menú" onClick={() => setMenuOpen(true)}><Menu size={21} /></button>
            <div className="breadcrumbs"><span>EduNation</span><span className="breadcrumb-slash">/</span><strong>{pageTitle}</strong></div>
          </div>
          <div className="topbar-actions">
            <label className="search-box"><Search size={17} /><input aria-label="Buscar" placeholder="Buscar..." /><kbd>Ctrl K</kbd></label>
            <NotificationCenter />
            <div className="topbar-divider" />
            <button className="profile-button" onClick={() => void signOut().then(() => navigate('/login', { replace: true }))} title="Cerrar sesión">
              <div className="profile-avatar">{initials}</div>
              <div className="profile-copy"><strong>{user?.email ?? 'Cuenta'}</strong><span>{user?.institutionRole ?? user?.roles?.[0] ?? 'Sesión activa'} · Cerrar sesión</span></div>
              <ChevronDown size={15} />
            </button>
          </div>
        </header>
        <div className="page-content"><Outlet /></div>
      </main>
    </div>
  )
}
