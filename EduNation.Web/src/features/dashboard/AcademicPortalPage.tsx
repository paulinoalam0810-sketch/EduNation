import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Activity, BookOpen, CalendarCheck2, GraduationCap, Users } from 'lucide-react'
import { apiRequest } from '../../services/api'

type Section = { id: string; code: string; name: string | null; course: string; academicPeriodId: string }
type TeacherSection = Section & { capacity: number }
type LinkedStudent = { id: string; firstName: string; lastName: string; relationship: string; isPrimary: boolean }
type StudentResult = { weightedScore: number | null; totalWeight: number; gradesCount: number }
type Attendance = { totalRecords: number; presentCount: number; absentCount: number; lateCount: number; excusedCount: number; attendanceRate: number | null }
type TeacherReport = { grades: { activeStudentCount: number; studentsWithPublishedGrades: number; studentsPendingGrades: number; classAverage: number | null }; attendance: Attendance }

type Props = { role: 'Student' | 'Teacher' | 'Guardian' }

function SectionLabel({ section }: { section: Section }) {
  return <>{section.course} · {section.name || section.code}</>
}

function Metric({ label, value, detail }: { label: string; value: string; detail?: string }) {
  return <article className="stat-card"><div className="stat-card-top"><span>{label}</span><div className="stat-icon stat-icon-teal"><Activity size={18} /></div></div><div className="stat-value">{value}</div>{detail && <div className="stat-foot"><span>{detail}</span></div>}</article>
}

export function AcademicPortalPage({ role }: Props) {
  const [studentId, setStudentId] = useState('')
  const [sectionId, setSectionId] = useState('')

  const studentSectionsQ = useQuery({
    queryKey: ['my-academic', 'student', 'sections'],
    queryFn: () => apiRequest<Section[]>('/my-academic/student/sections'),
    enabled: role === 'Student',
  })
  const teacherSectionsQ = useQuery({
    queryKey: ['my-academic', 'teacher', 'sections'],
    queryFn: () => apiRequest<TeacherSection[]>('/my-academic/teacher/sections'),
    enabled: role === 'Teacher',
  })
  const guardianStudentsQ = useQuery({
    queryKey: ['my-academic', 'guardian', 'students'],
    queryFn: () => apiRequest<LinkedStudent[]>('/my-academic/guardian/students'),
    enabled: role === 'Guardian',
  })
  const guardianStudents = guardianStudentsQ.data ?? []
  const activeStudentId = guardianStudents.some(student => student.id === studentId)
    ? studentId : guardianStudents[0]?.id ?? ''

  const guardianSectionsQ = useQuery({
    queryKey: ['my-academic', 'guardian', activeStudentId, 'sections'],
    queryFn: () => apiRequest<Section[]>(`/my-academic/guardian/students/${activeStudentId}/sections`),
    enabled: role === 'Guardian' && !!activeStudentId,
  })

  const sections = useMemo(
    () => role === 'Student' ? studentSectionsQ.data ?? [] : guardianSectionsQ.data ?? [],
    [role, studentSectionsQ.data, guardianSectionsQ.data],
  )
  const activeSectionId = sections.some(section => section.id === sectionId)
    ? sectionId : sections[0]?.id ?? ''

  const studentBase = role === 'Guardian' ? `/my-academic/guardian/students/${activeStudentId}/sections/${activeSectionId}` : `/my-academic/student/sections/${activeSectionId}`
  const resultsQ = useQuery({
    queryKey: ['my-academic', role, activeStudentId, activeSectionId, 'results'],
    queryFn: () => apiRequest<StudentResult>(studentBase + '/results'),
    enabled: role !== 'Teacher' && !!activeSectionId && (role !== 'Guardian' || !!activeStudentId),
  })
  const attendanceQ = useQuery({
    queryKey: ['my-academic', role, activeStudentId, activeSectionId, 'attendance'],
    queryFn: () => apiRequest<Attendance>(studentBase + '/attendance'),
    enabled: role !== 'Teacher' && !!activeSectionId && (role !== 'Guardian' || !!activeStudentId),
  })

  const teacherReportsQ = useQuery({
    queryKey: ['my-academic', 'teacher', 'reports', teacherSectionsQ.data?.map(section => section.id).join('|')],
    queryFn: async () => {
      const sections = teacherSectionsQ.data ?? []
      return Promise.all(sections.map(async section => ({
        section,
        report: await apiRequest<TeacherReport>(`/my-academic/teacher/sections/${section.id}/report`),
      })))
    },
    enabled: role === 'Teacher' && !!teacherSectionsQ.data,
  })

  const linkedStudent = guardianStudents.find(student => student.id === activeStudentId)
  const isLoading = role === 'Student' ? studentSectionsQ.isPending
    : role === 'Teacher' ? teacherSectionsQ.isPending
      : guardianStudentsQ.isPending || (!!activeStudentId && guardianSectionsQ.isPending)
  const error = studentSectionsQ.error || teacherSectionsQ.error || guardianStudentsQ.error || guardianSectionsQ.error || resultsQ.error || attendanceQ.error || teacherReportsQ.error

  const title = role === 'Student' ? 'Mi espacio académico' : role === 'Teacher' ? 'Mi espacio docente' : 'Portal de familias'
  const subtitle = role === 'Student' ? 'Consulta tus asignaturas, resultados y asistencia.' : role === 'Teacher' ? 'Revisa tus secciones asignadas y el avance académico de tus grupos.' : 'Da seguimiento a la actividad académica de los estudiantes vinculados a tu cuenta.'

  return <div className="students-page academic-portal">
    <section className="students-heading">
      <div><p className="eyebrow">PORTAL PERSONAL</p><h1>{title}</h1><p className="students-subtitle">{subtitle}</p></div>
      <span className="student-status student-status-active"><GraduationCap size={14} /> {role === 'Student' ? 'Estudiante' : role === 'Teacher' ? 'Docente' : 'Tutor'}</span>
    </section>

    {isLoading && <div className="students-state">Cargando tu información académica…</div>}
    {error && <p className="students-error" role="alert">{error instanceof Error ? error.message : 'No fue posible cargar la información.'}</p>}

    {role === 'Student' && !isLoading && !error && <>
      {studentSectionsQ.data?.length ? <>
        <section className="students-form-panel">
          <div className="students-form-heading"><div><h2>Mis asignaturas</h2><p>Solo se muestran las secciones en las que tienes una matrícula activa.</p></div></div>
          <div className="portal-section-list">{studentSectionsQ.data.map(section => <button key={section.id} className={section.id === activeSectionId ? 'portal-section portal-section-active' : 'portal-section'} onClick={() => setSectionId(section.id)}><BookOpen size={17} /><span><strong><SectionLabel section={section} /></strong><small>{section.code}</small></span></button>)}</div>
        </section>
        {activeSectionId && <section className="stats-grid"><Metric label="Resultado acumulado" value={resultsQ.data?.weightedScore == null ? '—' : `${resultsQ.data.weightedScore.toFixed(2)}%`} detail={resultsQ.data ? `${resultsQ.data.gradesCount} calificaciones publicadas` : 'Sin calificaciones publicadas'} /><Metric label="Asistencia" value={attendanceQ.data?.attendanceRate == null ? '—' : `${attendanceQ.data.attendanceRate.toFixed(1)}%`} detail={attendanceQ.data ? `${attendanceQ.data.presentCount} presentes · ${attendanceQ.data.absentCount} ausencias` : 'Sin registros de asistencia'} /><Metric label="Registros de asistencia" value={String(attendanceQ.data?.totalRecords ?? 0)} detail="En esta asignatura" /></section>}
      </> : <div className="students-empty"><div><BookOpen size={22} /></div><strong>Aún no tienes asignaturas asignadas</strong><p>Cuando la institución complete tu matrícula, tus asignaturas aparecerán aquí.</p></div>}
    </>}

    {role === 'Teacher' && !isLoading && !error && <>
      {teacherSectionsQ.data?.length ? <div className="portal-report-list">{(teacherReportsQ.data ?? []).map(({ section, report }) => <section className="students-form-panel" key={section.id}><div className="students-form-heading"><div><h2><SectionLabel section={section} /></h2><p>{section.code} · Capacidad {section.capacity}</p></div><span className="student-status student-status-active">Asignada</span></div><div className="stats-grid portal-inline-stats"><Metric label="Estudiantes activos" value={String(report.grades.activeStudentCount)} /><Metric label="Promedio del grupo" value={report.grades.classAverage == null ? '—' : `${report.grades.classAverage.toFixed(1)}%`} /><Metric label="Pendientes de notas" value={String(report.grades.studentsPendingGrades)} /><Metric label="Asistencia" value={report.attendance.attendanceRate == null ? '—' : `${report.attendance.attendanceRate.toFixed(1)}%`} /></div></section>)}</div> : <div className="students-empty"><div><Users size={22} /></div><strong>No tienes secciones asignadas</strong><p>Cuando la institución te asigne una sección, aparecerá en este espacio.</p></div>}
      {teacherReportsQ.isPending && teacherSectionsQ.data?.length ? <div className="students-state">Cargando reportes de tus secciones…</div> : null}
    </>}

    {role === 'Guardian' && !isLoading && !error && <>
      {guardianStudentsQ.data?.length ? <>
        <section className="students-form-panel"><div className="students-form-heading"><div><h2>Estudiantes vinculados</h2><p>Solo aparecen vínculos aprobados por la institución.</p></div></div><div className="portal-section-list">{guardianStudentsQ.data.map(student => <button key={student.id} className={student.id === activeStudentId ? 'portal-section portal-section-active' : 'portal-section'} onClick={() => { setStudentId(student.id); setSectionId('') }}><Users size={17} /><span><strong>{student.firstName} {student.lastName}</strong><small>{student.relationship}{student.isPrimary ? ' · Tutor principal' : ''}</small></span></button>)}</div></section>
        {guardianSectionsQ.data?.length ? <><section className="students-form-panel"><div className="students-form-heading"><div><h2>Asignaturas de {linkedStudent?.firstName}</h2><p>Selecciona una asignatura para consultar sus resultados y asistencia.</p></div></div><div className="portal-section-list">{guardianSectionsQ.data.map(section => <button key={section.id} className={section.id === activeSectionId ? 'portal-section portal-section-active' : 'portal-section'} onClick={() => setSectionId(section.id)}><BookOpen size={17} /><span><strong><SectionLabel section={section} /></strong><small>{section.code}</small></span></button>)}</div></section>{activeSectionId && <section className="stats-grid"><Metric label="Resultado acumulado" value={resultsQ.data?.weightedScore == null ? '—' : `${resultsQ.data.weightedScore.toFixed(2)}%`} detail={resultsQ.data ? `${resultsQ.data.gradesCount} calificaciones publicadas` : 'Sin calificaciones publicadas'} /><Metric label="Asistencia" value={attendanceQ.data?.attendanceRate == null ? '—' : `${attendanceQ.data.attendanceRate.toFixed(1)}%`} detail={attendanceQ.data ? `${attendanceQ.data.presentCount} presentes · ${attendanceQ.data.absentCount} ausencias` : 'Sin registros de asistencia'} /><Metric label="Registros de asistencia" value={String(attendanceQ.data?.totalRecords ?? 0)} detail="En esta asignatura" /></section>}</> : <div className="students-empty"><div><CalendarCheck2 size={22} /></div><strong>No hay asignaturas activas</strong><p>Este estudiante aún no tiene matrículas activas para consultar.</p></div>}
      </> : <div className="students-empty"><div><Users size={22} /></div><strong>No hay estudiantes vinculados</strong><p>Solicita a la institución que registre y apruebe el vínculo con tu cuenta de tutor.</p></div>}
    </>}
  </div>
}
