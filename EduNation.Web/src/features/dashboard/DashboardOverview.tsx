import { Link } from 'react-router-dom'
import {
  ArrowRight, BookOpen, CalendarCheck2, GraduationCap, Plus, Users, UserRound,
} from 'lucide-react'

export type AcademicPeriod = {
  id: string
  name: string
  code: string
  startDate: string
  endDate: string
  isActive: boolean
}

export type AcademicOverviewData = {
  academicPeriodId: string
  activeCourseSections: number
  activeEnrollments: number
  activeStudents: number
  enrollmentsWithPublishedGrades: number
  enrollmentsPendingGrades: number
  averageResult: number | null
  highestResult: number | null
  lowestResult: number | null
}

export type AttendanceOverviewData = {
  academicPeriodId: string
  activeCourseSections: number
  activeEnrollments: number
  totalAttendanceRecords: number
  present: number
  absent: number
  late: number
  excused: number
  attendanceRate: number | null
}

type DashboardOverviewProps = {
  activePeriod: AcademicPeriod | null
  periodsPending: boolean
  periodsError: Error | null
  overview: { academic: AcademicOverviewData; attendance: AttendanceOverviewData } | undefined
  overviewPending: boolean
  overviewError: Error | null
}

const periodDateFormatter = new Intl.DateTimeFormat('es-DO', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})

function formatPeriodDate(value: string) {
  const date = new Date(`${value}T00:00:00`)
  return Number.isNaN(date.getTime()) ? value : periodDateFormatter.format(date)
}

export function DashboardOverview({
  activePeriod,
  periodsPending,
  periodsError,
  overview,
  overviewPending,
  overviewError,
}: DashboardOverviewProps) {
  const academic = overview?.academic
  const attendance = overview?.attendance
  const attendanceTotal = attendance ? attendance.present + attendance.absent + attendance.late : 0
  const presentShare = attendanceTotal ? attendance!.present / attendanceTotal * 100 : 0
  const lateShare = attendanceTotal ? attendance!.late / attendanceTotal * 100 : 0
  const absentStart = presentShare + lateShare
  const gradeTotal = academic ? academic.enrollmentsWithPublishedGrades + academic.enrollmentsPendingGrades : 0
  const publishedGradeShare = gradeTotal ? academic!.enrollmentsWithPublishedGrades / gradeTotal * 100 : 0

  const stats = [
    { label: 'Estudiantes activos', value: academic ? academic.activeStudents.toLocaleString('es-DO') : '—', note: 'Con matrícula en el período', icon: Users, tone: 'blue' },
    { label: 'Matrículas activas', value: academic ? academic.activeEnrollments.toLocaleString('es-DO') : '—', note: 'En secciones activas', icon: UserRound, tone: 'petrol' },
    { label: 'Secciones activas', value: academic ? academic.activeCourseSections.toLocaleString('es-DO') : '—', note: 'Del período académico', icon: BookOpen, tone: 'slate' },
    { label: 'Promedio académico', value: academic?.averageResult == null ? '—' : `${academic.averageResult.toFixed(1)}%`, note: 'Calificaciones publicadas', icon: GraduationCap, tone: 'gold' },
  ]

  return (
    <div className="dashboard-page">
      <section className="dashboard-welcome" aria-labelledby="dashboard-title">
        <div className="dashboard-welcome-copy">
          <div className="dashboard-context"><span className="dashboard-context-mark" /><span>Resumen institucional</span></div>
          <h1 id="dashboard-title">Bienvenido a EduNation</h1>
          <p className="welcome-subtitle">Consulta la actividad académica y los indicadores de tu institución.</p>
          {activePeriod && (
            <div className="dashboard-period" aria-label={`Período activo: ${activePeriod.name}`}>
              <CalendarCheck2 size={15} aria-hidden="true" />
              <strong>{activePeriod.name}</strong>
              <span>{formatPeriodDate(activePeriod.startDate)} – {formatPeriodDate(activePeriod.endDate)}</span>
            </div>
          )}
        </div>
        <Link className="dashboard-primary-action" to="/students"><Plus size={17} aria-hidden="true" /> Nueva matrícula</Link>
      </section>

      {periodsPending && <div className="dashboard-state" role="status" aria-live="polite">Cargando períodos académicos…</div>}
      {periodsError && <p className="dashboard-error" role="alert">No se pudieron cargar los períodos académicos. {periodsError.message}</p>}
      {!periodsPending && !periodsError && !activePeriod && (
        <section className="dashboard-empty" aria-labelledby="dashboard-empty-title">
          <div className="dashboard-empty-icon"><CalendarCheck2 size={22} aria-hidden="true" /></div>
          <div><h2 id="dashboard-empty-title">No hay un período académico activo</h2><p>Activa o crea un período para consultar los indicadores institucionales.</p></div>
          <Link className="dashboard-secondary-action" to="/academics">Configurar período <ArrowRight size={15} aria-hidden="true" /></Link>
        </section>
      )}
      {overviewPending && activePeriod && <div className="dashboard-state" role="status" aria-live="polite">Cargando indicadores del período…</div>}
      {overviewError && <p className="dashboard-error" role="alert">No se pudieron cargar los indicadores. {overviewError.message}</p>}

      {overview && (
        <>
          <section className="dashboard-metrics" aria-label="Indicadores institucionales">
            {stats.map(({ label, value, note, icon: Icon, tone }) => (
              <article className="dashboard-metric" key={label}>
                <div className="dashboard-metric-heading"><span>{label}</span><span className={`dashboard-metric-icon dashboard-metric-icon-${tone}`}><Icon size={19} aria-hidden="true" /></span></div>
                <strong className="dashboard-metric-value">{value}</strong>
                <span className="dashboard-metric-note">{note}</span>
              </article>
            ))}
          </section>

          <section className="dashboard-insights" aria-label="Indicadores de asistencia y rendimiento">
            <article className="dashboard-insight dashboard-attendance">
              <header className="dashboard-insight-heading">
                <div><span className="dashboard-section-kicker">Seguimiento diario</span><h2>Asistencia del período</h2><p>Registros de asistencia contabilizados</p></div>
                <Link to="/attendance" aria-label="Ver todos los registros de asistencia">Ver detalle <ArrowRight size={15} aria-hidden="true" /></Link>
              </header>
              <div className="dashboard-attendance-content">
                <div
                  className="dashboard-attendance-ring"
                  role="img"
                  aria-label={`Asistencia: ${attendance?.attendanceRate == null ? 'sin datos' : `${attendance.attendanceRate.toFixed(1)} por ciento`}`}
                  style={{ background: `conic-gradient(var(--en-petrol) 0 ${presentShare}%, #FBBF24 ${presentShare}% ${absentStart}%, #FCA5A5 ${absentStart}% 100%)` }}
                >
                  <div><strong>{attendance?.attendanceRate == null ? '—' : `${attendance.attendanceRate.toFixed(1)}%`}</strong><span>Asistencia</span></div>
                </div>
                <div className="dashboard-attendance-legend">
                  <div><span className="dashboard-legend-dot dashboard-legend-present" /><span>Presentes</span><strong>{attendance?.present.toLocaleString('es-DO') ?? '—'}</strong></div>
                  <div><span className="dashboard-legend-dot dashboard-legend-absent" /><span>Ausentes</span><strong>{attendance?.absent.toLocaleString('es-DO') ?? '—'}</strong></div>
                  <div><span className="dashboard-legend-dot dashboard-legend-late" /><span>Tardanzas</span><strong>{attendance?.late.toLocaleString('es-DO') ?? '—'}</strong></div>
                  <div><span className="dashboard-legend-dot dashboard-legend-excused" /><span>Justificadas</span><strong>{attendance?.excused.toLocaleString('es-DO') ?? '—'}</strong></div>
                </div>
              </div>
              <footer className="dashboard-insight-footer"><span>{attendance?.totalAttendanceRecords.toLocaleString('es-DO') ?? 0} registros en el período</span><span>Datos institucionales</span></footer>
            </article>

            <article className="dashboard-insight dashboard-performance">
              <header className="dashboard-insight-heading">
                <div><span className="dashboard-section-kicker">Resultados académicos</span><h2>Rendimiento académico</h2><p>Calificaciones publicadas del período</p></div>
                <Link to="/grades" aria-label="Ver calificaciones">Ver detalle <ArrowRight size={15} aria-hidden="true" /></Link>
              </header>
              <div className="dashboard-performance-main">
                <strong>{academic?.averageResult == null ? '—' : `${academic.averageResult.toFixed(1)}%`}</strong>
                <span>Promedio general</span>
              </div>
              <div className="dashboard-grade-progress" aria-label={`${publishedGradeShare.toFixed(0)} por ciento de matrículas con calificaciones publicadas`}>
                <div><span>Calificaciones publicadas</span><strong>{academic?.enrollmentsWithPublishedGrades.toLocaleString('es-DO') ?? 0}</strong></div>
                <div className="dashboard-grade-track"><span style={{ width: `${publishedGradeShare}%` }} /></div>
                <div className="dashboard-grade-caption"><span>{publishedGradeShare.toFixed(0)}% registradas</span><span>{academic?.enrollmentsPendingGrades.toLocaleString('es-DO') ?? 0} pendientes</span></div>
              </div>
              <div className="dashboard-performance-range">
                <div><span>Resultado más alto</span><strong>{academic?.highestResult == null ? '—' : `${academic.highestResult.toFixed(1)}%`}</strong></div>
                <div><span>Resultado más bajo</span><strong>{academic?.lowestResult == null ? '—' : `${academic.lowestResult.toFixed(1)}%`}</strong></div>
              </div>
              <footer className="dashboard-insight-footer"><span>Resumen de resultados publicados</span><span>Datos institucionales</span></footer>
            </article>
          </section>
        </>
      )}

      <section className="dashboard-shortcuts" aria-labelledby="dashboard-shortcuts-title">
        <div className="dashboard-shortcuts-heading"><div><span className="dashboard-section-kicker">Acciones frecuentes</span><h2 id="dashboard-shortcuts-title">Continúa con tu gestión</h2></div><span>Accesos directos</span></div>
        <div className="dashboard-shortcuts-list">
          <Link to="/students"><span className="dashboard-shortcut-icon"><Users size={18} aria-hidden="true" /></span><span><strong>Gestionar estudiantes</strong><small>Consultar y administrar</small></span><ArrowRight size={16} aria-hidden="true" /></Link>
          <Link to="/academics"><span className="dashboard-shortcut-icon"><BookOpen size={18} aria-hidden="true" /></span><span><strong>Período académico</strong><small>Organizar la actividad</small></span><ArrowRight size={16} aria-hidden="true" /></Link>
          <Link to="/attendance"><span className="dashboard-shortcut-icon"><CalendarCheck2 size={18} aria-hidden="true" /></span><span><strong>Asistencia</strong><small>Registrar y consultar</small></span><ArrowRight size={16} aria-hidden="true" /></Link>
        </div>
      </section>

      <footer className="dashboard-footer"><span>© 2026 EduNation. Gestión educativa.</span><span>Una visión clara de cada institución.</span></footer>
    </div>
  )
}
