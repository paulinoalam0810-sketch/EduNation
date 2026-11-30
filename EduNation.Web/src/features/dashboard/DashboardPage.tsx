import { Link } from 'react-router-dom'
import { useAuth } from '../../app/auth-context'
import { AcademicPortalPage } from './AcademicPortalPage'
import {
  ArrowDownRight, ArrowRight, ArrowUpRight, BookOpen, CalendarCheck2,
  GraduationCap, MoreHorizontal, Plus, Users, UserRound,
} from 'lucide-react'

const stats = [
  { label: 'Estudiantes activos', value: '1,284', change: '+8.2%', note: 'vs. período anterior', icon: Users, tone: 'blue' },
  { label: 'Docentes', value: '68', change: '+2.4%', note: 'vs. período anterior', icon: UserRound, tone: 'violet' },
  { label: 'Secciones activas', value: '42', change: '+4.1%', note: 'vs. período anterior', icon: BookOpen, tone: 'teal' },
  { label: 'Asistencia de hoy', value: '94.6%', change: '-1.2%', note: 'vs. ayer', icon: CalendarCheck2, tone: 'amber' },
]

const activities = [
  { initials: 'MR', color: 'lavender', title: 'Nueva matrícula registrada', detail: 'María Rodríguez · 2do de Secundaria', time: 'Hace 12 min' },
  { initials: 'JC', color: 'mint', title: 'Asistencia completada', detail: 'Juan Carlos Pérez · Matemáticas', time: 'Hace 38 min' },
  { initials: 'AL', color: 'peach', title: 'Calificaciones publicadas', detail: 'Ana López · Ciencias Naturales', time: 'Hace 1 h' },
]

export function DashboardPage() {
  const { user } = useAuth()
  const portalRole = user?.institutionRole ?? user?.roles.find(role => ['Student', 'Teacher', 'Guardian'].includes(role))
  if (portalRole === 'Student' || portalRole === 'Teacher' || portalRole === 'Guardian') {
    return <AcademicPortalPage role={portalRole} />
  }

  return (
    <div className="dashboard-page">
      <section className="welcome-row">
        <div>
          <p className="eyebrow">VISTA PRELIMINAR · DATOS DE DEMOSTRACIÓN</p>
          <h1>¡Bienvenido a EduNation! <span>✦</span></h1>
          <p className="welcome-subtitle">Aquí tienes el resumen de lo que ocurre en tu institución.</p>
        </div>
        <Link className="primary-button" to="/students"><Plus size={17} /> Nueva matrícula</Link>
      </section>

      <section className="stats-grid" aria-label="Resumen institucional">
        {stats.map(({ label, value, change, note, icon: Icon, tone }) => (
          <article className="stat-card" key={label}>
            <div className="stat-card-top"><span>{label}</span><div className={'stat-icon stat-icon-' + tone}><Icon size={19} /></div></div>
            <div className="stat-value">{value}</div>
            <div className="stat-foot">
              <span className={change.startsWith('-') ? 'change-negative' : 'change-positive'}>
                {change.startsWith('-') ? <ArrowDownRight size={14} /> : <ArrowUpRight size={14} />}{change}
              </span>
              <span>{note}</span>
            </div>
          </article>
        ))}
      </section>

      <section className="dashboard-grid">
        <article className="panel attendance-panel">
          <div className="panel-heading">
            <div><h2>Asistencia general</h2><p>Resumen de asistencia de hoy</p></div>
            <button className="more-button" aria-label="Más opciones"><MoreHorizontal size={20} /></button>
          </div>
          <div className="attendance-summary">
            <div className="attendance-ring"><div><strong>94.6%</strong><span>Presentes</span></div></div>
            <div className="attendance-legend">
              <div><i className="legend-present" /><span>Presentes</span><strong>1,215</strong></div>
              <div><i className="legend-absent" /><span>Ausentes</span><strong>52</strong></div>
              <div><i className="legend-late" /><span>Tardanzas</span><strong>17</strong></div>
            </div>
          </div>
          <div className="panel-footer"><span>Última actualización: hace 5 minutos</span><Link to="/attendance">Ver asistencia <ArrowRight size={14} /></Link></div>
        </article>

        <article className="panel calendar-panel">
          <div className="panel-heading">
            <div><h2>Próximas actividades</h2><p>Agenda institucional de demostración</p></div>
            <Link className="text-action" to="/academics">Ver calendario <ArrowRight size={14} /></Link>
          </div>
          <div className="event-list">
            <div className="event-item"><div className="event-date"><strong>30</strong><span>NOV</span></div><div className="event-info"><strong>Evaluaciones del primer ciclo</strong><span>08:00 AM · Todas las secciones</span></div><span className="event-tag event-tag-blue">Académico</span></div>
            <div className="event-item"><div className="event-date"><strong>02</strong><span>DIC</span></div><div className="event-info"><strong>Reunión de padres y tutores</strong><span>09:30 AM · Salón de actos</span></div><span className="event-tag event-tag-violet">Comunidad</span></div>
            <div className="event-item"><div className="event-date"><strong>05</strong><span>DIC</span></div><div className="event-info"><strong>Cierre de calificaciones</strong><span>04:00 PM · Docentes</span></div><span className="event-tag event-tag-amber">Académico</span></div>
          </div>
        </article>

        <article className="panel activity-panel">
          <div className="panel-heading">
            <div><h2>Actividad reciente</h2><p>Últimos movimientos de demostración</p></div>
            <button className="more-button" aria-label="Más opciones"><MoreHorizontal size={20} /></button>
          </div>
          <div className="activity-list">
            {activities.map((item) => (
              <div className="activity-item" key={item.title}>
                <div className={'activity-avatar avatar-' + item.color}>{item.initials}</div>
                <div className="activity-info"><strong>{item.title}</strong><span>{item.detail}</span></div>
                <time>{item.time}</time>
              </div>
            ))}
          </div>
          <div className="panel-footer"><span>Actividad de ejemplo</span><Link to="/students">Ver estudiantes <ArrowRight size={14} /></Link></div>
        </article>

        <article className="quick-actions-panel">
          <div>
            <div className="quick-actions-icon"><GraduationCap size={22} /></div>
            <h2>Todo listo para comenzar</h2>
            <p>Accede rápidamente a las tareas más comunes de tu institución.</p>
          </div>
          <Link to="/students"><Users size={17} /><span>Gestionar estudiantes</span><ArrowRight size={15} /></Link>
          <Link to="/academics"><BookOpen size={17} /><span>Organizar período académico</span><ArrowRight size={15} /></Link>
          <Link to="/attendance"><CalendarCheck2 size={17} /><span>Registrar asistencia</span><ArrowRight size={15} /></Link>
        </article>
      </section>

      <footer className="dashboard-footer">
        <span>© 2026 EduNation. Gestión educativa inteligente.</span>
        <span>Construido para impulsar la educación.</span>
      </footer>
    </div>
  )
}
