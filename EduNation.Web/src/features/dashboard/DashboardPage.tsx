import { Link } from 'react-router-dom'
import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../../app/auth-context'
import { apiRequest } from '../../services/api'
import { AcademicPortalPage } from './AcademicPortalPage'
import {
  ArrowRight, BookOpen, CalendarCheck2, GraduationCap, Plus, Users, UserRound,
} from 'lucide-react'

type AcademicPeriod = {
  id: string
  name: string
  code: string
  startDate: string
  endDate: string
  isActive: boolean
}

type AcademicOverview = {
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

type AttendanceOverview = {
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

export function DashboardPage() {
  const { user } = useAuth()
  const activeInstitutionId = user?.institutionId ?? ''
  const portalRole = user?.institutionRole ?? user?.roles.find(role => ['Student', 'Teacher', 'Guardian'].includes(role))
  const isPersonalPortal = portalRole === 'Student' || portalRole === 'Teacher' || portalRole === 'Guardian'

  const periodsQuery = useQuery({
    queryKey: ['dashboard', activeInstitutionId, 'academic-periods'],
    queryFn: () => apiRequest<AcademicPeriod[]>('/academic-periods'),
    enabled: !!user && !isPersonalPortal,
  })

  const activePeriod = useMemo(
    () => periodsQuery.data?.filter(period => period.isActive)
      .sort((left, right) => right.startDate.localeCompare(left.startDate))[0] ?? null,
    [periodsQuery.data],
  )

  const overviewQuery = useQuery({
    queryKey: ['dashboard', activeInstitutionId, 'overview', activePeriod?.id],
    queryFn: async () => {
      const [academic, attendance] = await Promise.all([
        apiRequest<AcademicOverview>(`/reports/academic-periods/${activePeriod!.id}/academic`),
        apiRequest<AttendanceOverview>(`/reports/academic-periods/${activePeriod!.id}/attendance`),
      ])
      return { academic, attendance }
    },
    enabled: !!activePeriod && !isPersonalPortal,
  })

  if (portalRole === 'Student' || portalRole === 'Teacher' || portalRole === 'Guardian') {
    return <AcademicPortalPage role={portalRole} />
  }

  const overview = overviewQuery.data
  const academic = overview?.academic
  const attendance = overview?.attendance
  const attendanceTotal = attendance ? attendance.present + attendance.absent + attendance.late : 0
  const presentShare = attendanceTotal ? attendance!.present / attendanceTotal * 100 : 0
  const lateShare = attendanceTotal ? attendance!.late / attendanceTotal * 100 : 0
  const absentStart = presentShare + lateShare

  const stats = [
    { label: 'Estudiantes activos', value: academic ? academic.activeStudents.toLocaleString() : '—', note: 'Con matrícula en el período', icon: Users, tone: 'blue' },
    { label: 'Matrículas activas', value: academic ? academic.activeEnrollments.toLocaleString() : '—', note: 'En secciones activas', icon: UserRound, tone: 'violet' },
    { label: 'Secciones activas', value: academic ? academic.activeCourseSections.toLocaleString() : '—', note: 'Del período académico', icon: BookOpen, tone: 'teal' },
    { label: 'Promedio académico', value: academic?.averageResult == null ? '—' : `${academic.averageResult.toFixed(1)}%`, note: 'Calificaciones publicadas', icon: GraduationCap, tone: 'amber' },
  ]

  return (
    <div className="dashboard-page">
      <section className="welcome-row">
        <div>
          <p className="eyebrow">RESUMEN INSTITUCIONAL</p>
          <h1>¡Bienvenido a EduNation! <span>✦</span></h1>
          <p className="welcome-subtitle">{activePeriod ? `Indicadores reales de ${activePeriod.name}.` : 'Administra la actividad académica de tu institución desde un solo lugar.'}</p>
        </div>
        <Link className="primary-button" to="/students"><Plus size={17} /> Nueva matrícula</Link>
      </section>

      {periodsQuery.isPending && <div className="students-state">Cargando períodos académicos…</div>}
      {periodsQuery.error && <p className="students-error" role="alert">{periodsQuery.error.message}</p>}
      {!periodsQuery.isPending && !periodsQuery.error && !activePeriod && <div className="students-empty"><div><CalendarCheck2 size={22} /></div><strong>No hay un período académico activo</strong><p>Activa o crea un período académico para ver los indicadores institucionales.</p><Link className="primary-button" to="/academics">Configurar período académico <ArrowRight size={15} /></Link></div>}
      {overviewQuery.isPending && <div className="students-state">Cargando indicadores del período…</div>}
      {overviewQuery.error && <p className="students-error" role="alert">{overviewQuery.error.message}</p>}

      {overview && <>
        <section className="stats-grid" aria-label="Resumen institucional">
          {stats.map(({ label, value, note, icon: Icon, tone }) => (
            <article className="stat-card" key={label}>
              <div className="stat-card-top"><span>{label}</span><div className={'stat-icon stat-icon-' + tone}><Icon size={19} /></div></div>
              <div className="stat-value">{value}</div>
              <div className="stat-foot"><span>{note}</span></div>
            </article>
          ))}
        </section>

        <section className="dashboard-grid dashboard-grid-live">
          <article className="panel attendance-panel">
            <div className="panel-heading"><div><h2>Asistencia del período</h2><p>{activePeriod?.name}</p></div></div>
            <div className="attendance-summary">
              <div className="attendance-ring" style={{ background: `conic-gradient(var(--en-petrol) 0 ${presentShare}%, #FDE68A ${presentShare}% ${absentStart}%, #FCA5A5 ${absentStart}% 100%)` }}>
                <div><strong>{attendance?.attendanceRate == null ? '—' : `${attendance.attendanceRate.toFixed(1)}%`}</strong><span>Asistencia</span></div>
              </div>
              <div className="attendance-legend">
                <div><i className="legend-present" /><span>Presentes</span><strong>{attendance?.present.toLocaleString() ?? '—'}</strong></div>
                <div><i className="legend-absent" /><span>Ausentes</span><strong>{attendance?.absent.toLocaleString() ?? '—'}</strong></div>
                <div><i className="legend-late" /><span>Tardanzas</span><strong>{attendance?.late.toLocaleString() ?? '—'}</strong></div>
                <div><i className="legend-excused" /><span>Justificadas</span><strong>{attendance?.excused.toLocaleString() ?? '—'}</strong></div>
              </div>
            </div>
            <div className="panel-footer"><span>{attendance?.totalAttendanceRecords.toLocaleString() ?? 0} registros contabilizados</span><Link to="/attendance">Ver asistencia <ArrowRight size={14} /></Link></div>
          </article>

          <article className="panel academic-performance-panel">
            <div className="panel-heading"><div><h2>Rendimiento académico</h2><p>Resultados publicados del período</p></div></div>
            <div className="performance-average"><strong>{academic?.averageResult == null ? '—' : `${academic.averageResult.toFixed(1)}%`}</strong><span>Promedio general</span></div>
            <div className="performance-range">
              <div><span>Resultado más alto</span><strong>{academic?.highestResult == null ? '—' : `${academic.highestResult.toFixed(1)}%`}</strong></div>
              <div><span>Resultado más bajo</span><strong>{academic?.lowestResult == null ? '—' : `${academic.lowestResult.toFixed(1)}%`}</strong></div>
            </div>
            <div className="performance-pending"><span>Matrículas con calificaciones pendientes</span><strong>{academic?.enrollmentsPendingGrades.toLocaleString() ?? 0}</strong></div>
            <div className="panel-footer"><span>{academic?.enrollmentsWithPublishedGrades.toLocaleString() ?? 0} matrículas con notas publicadas</span><Link to="/grades">Ver calificaciones <ArrowRight size={14} /></Link></div>
          </article>
        </section>
      </>}

      <section className="quick-actions-panel">
        <div><div className="quick-actions-icon"><GraduationCap size={22} /></div><h2>Accesos rápidos</h2><p>Continúa con las tareas habituales de tu institución.</p></div>
        <Link to="/students"><Users size={17} /><span>Gestionar estudiantes</span><ArrowRight size={15} /></Link>
        <Link to="/academics"><BookOpen size={17} /><span>Organizar período académico</span><ArrowRight size={15} /></Link>
        <Link to="/attendance"><CalendarCheck2 size={17} /><span>Registrar asistencia</span><ArrowRight size={15} /></Link>
      </section>

      <footer className="dashboard-footer"><span>© 2026 EduNation. Gestión educativa inteligente.</span><span>Construido para impulsar la educación.</span></footer>
    </div>
  )
}
