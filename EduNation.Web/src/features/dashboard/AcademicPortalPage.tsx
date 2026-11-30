import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Activity, BookOpen, CalendarCheck2, GraduationCap, Users, Save } from 'lucide-react'
import { apiRequest } from '../../services/api'
import { useAuth } from '../../app/auth-context'

type Section = { id: string; code: string; name: string | null; course: string; academicPeriodId: string }
type TeacherSection = Section & { capacity: number }
type LinkedStudent = { id: string; firstName: string; lastName: string; relationship: string; isPrimary: boolean }
type EvaluationResult = { evaluationId: string; name: string; description: string | null; evaluationDate: string; maxScore: number; weight: number; score: number | null; percentage: number | null; comments: string | null; isGraded: boolean }
type StudentResult = { weightedScore: number | null; totalWeight: number; gradesCount: number; evaluations: EvaluationResult[] }
type Attendance = { totalRecords: number; presentCount: number; absentCount: number; lateCount: number; excusedCount: number; attendanceRate: number | null }
type TeacherReport = { grades: { activeStudentCount: number; studentsWithPublishedGrades: number; studentsPendingGrades: number; classAverage: number | null }; attendance: Attendance }
type RosterStudent = { enrollmentId: string; studentId: string; firstName: string; lastName: string }
type TeacherEvaluation = { id: string; name: string; maxScore: number; weight: number; evaluationDate: string; isActive: boolean; isPublished: boolean }
type MySchedule = { courseSectionId: string; courseName: string; sectionCode: string; sectionName: string | null; academicPeriodName: string; dayOfWeek: number; startTime: string; endTime: string; campusName: string | null; location: string | null; deliveryMode: number }
type FinancialStatement = { currencyBalances: { currencyCode: string; totalCharges: number; totalAdjustments: number; totalPaid: number; outstandingBalance: number }[]; charges: { id: string; description: string; currencyCode: string; amount: number; adjustedAmount: number; paidAmount: number; balance: number; dueDate: string; status: number }[]; payments: { id: string; receiptNumber: string; paymentDate: string; amount: number; currencyCode: string; method: number }[] }

type Props = { role: 'Student' | 'Teacher' | 'Guardian' }

function SectionLabel({ section }: { section: Section }) {
  return <>{section.course} · {section.name || section.code}</>
}

function Metric({ label, value, detail }: { label: string; value: string; detail?: string }) {
  return <article className="stat-card"><div className="stat-card-top"><span>{label}</span><div className="stat-icon stat-icon-teal"><Activity size={18} /></div></div><div className="stat-value">{value}</div>{detail && <div className="stat-foot"><span>{detail}</span></div>}</article>
}

function FinancialSummary({ statement }: { statement: FinancialStatement }) {
  const formatMoney = (amount: number, currency: string) => {
    try { return new Intl.NumberFormat('es-DO', { style: 'currency', currency }).format(amount) }
    catch { return `${amount.toFixed(2)} ${currency}` }
  }
  return <section className="students-form-panel portal-finance-summary"><div className="students-form-heading"><div><h2>Estado de cuenta</h2><p>Consulta los cargos, pagos y saldos registrados por la institución.</p></div></div>
    {statement.currencyBalances.length ? <div className="finance-balance-grid">{statement.currencyBalances.map(balance => <article key={balance.currencyCode}><span>Saldo pendiente · {balance.currencyCode}</span><strong>{formatMoney(balance.outstandingBalance, balance.currencyCode)}</strong><small>Cargos {formatMoney(balance.totalCharges, balance.currencyCode)} · Ajustes {formatMoney(balance.totalAdjustments, balance.currencyCode)} · Pagado {formatMoney(balance.totalPaid, balance.currencyCode)}</small></article>)}</div> : <p className="students-state">No hay cargos financieros registrados.</p>}
    {statement.charges.length > 0 && <div className="portal-evaluation-list">{statement.charges.map(charge => <article className="portal-evaluation-row" key={charge.id}><div><strong>{charge.description}</strong><small>Vence {charge.dueDate.split('-').reverse().join('/')} · {['Pendiente', 'Pago parcial', 'Pagado', 'Exonerado'][charge.status] ?? 'Estado'}</small></div><div className="portal-evaluation-score"><strong>{formatMoney(charge.balance, charge.currencyCode)}</strong><small>Saldo</small></div></article>)}</div>}
    {statement.payments.length > 0 && <div className="portal-evaluation-list">{statement.payments.slice(0, 5).map(payment => <article className="portal-evaluation-row" key={payment.id}><div><strong>{payment.receiptNumber}</strong><small>{payment.paymentDate.split('-').reverse().join('/')} · {payment.method === 0 ? 'Efectivo' : 'Depósito bancario presencial'}</small></div><div className="portal-evaluation-score"><strong>{formatMoney(payment.amount, payment.currencyCode)}</strong><small>Pago registrado</small></div></article>)}</div>}
  </section>
}

function WeeklySchedule({ items, isLoading, error, title }: { items?: MySchedule[] | null; isLoading: boolean; error: unknown; title: string }) {
  const days = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado']
  const modes = ['Presencial', 'Virtual', 'Híbrida']
  return <section className="students-form-panel portal-weekly-schedule">
    <div className="students-form-heading"><div><h2>{title}</h2><p>Horario semanal correspondiente al período académico activo.</p></div></div>
    {isLoading ? <p className="students-state">Cargando horario…</p>
      : error ? <p className="students-error" role="alert">{error instanceof Error ? error.message : 'No fue posible cargar el horario.'}</p>
        : items?.length ? <div className="portal-evaluation-list">{items.map((item, index) => <article className="portal-evaluation-row" key={item.courseSectionId + '-' + item.dayOfWeek + '-' + item.startTime + '-' + index}>
          <div><strong>{days[item.dayOfWeek] ?? 'Día' } · {item.courseName}</strong><small>{item.sectionName || item.sectionCode} · {item.academicPeriodName}</small><small>{[item.campusName, item.location, modes[item.deliveryMode]].filter(Boolean).join(' · ')}</small></div>
          <div className="portal-evaluation-score"><strong>{item.startTime.slice(0, 5)} – {item.endTime.slice(0, 5)}</strong><small>{modes[item.deliveryMode] ?? 'Clase'}</small></div>
        </article>)}</div>
          : <p className="students-state">Todavía no se han publicado horarios para este período.</p>}
  </section>
}

function EvaluationHistory({ evaluations }: { evaluations?: EvaluationResult[] | null }) {
  const items = evaluations ?? []
  return <section className="students-form-panel portal-evaluation-history"><div className="students-form-heading"><div><h2>Historial de evaluaciones</h2><p>Solo se muestran las evaluaciones publicadas por la institución.</p></div></div>{items.length ? <div className="portal-evaluation-list">{items.map(item => <article className="portal-evaluation-row" key={item.evaluationId}><div><strong>{item.name}</strong><small>{item.evaluationDate.split('-').reverse().join('/')} · Ponderación {item.weight}%</small>{item.comments && <p>{item.comments}</p>}</div><div className="portal-evaluation-score">{item.score == null ? <span>Pendiente</span> : <><strong>{item.score} / {item.maxScore}</strong><small>{item.percentage?.toFixed(1)}%</small></>}</div></article>)}</div> : <p className="students-state">Aún no hay evaluaciones publicadas para esta asignatura.</p>}</section>
}

export function AcademicPortalPage({ role }: Props) {
  const { user } = useAuth()
  return <AcademicPortalContent key={`${user?.institutionId ?? 'no-institution'}:${role}`} role={role} />
}

function AcademicPortalContent({ role }: Props) {
  const { user } = useAuth()
  const activeInstitutionId = user?.institutionId ?? ''
  const [studentId, setStudentId] = useState('')
  const [sectionId, setSectionId] = useState('')
  const [teacherSectionId, setTeacherSectionId] = useState('')
  const [evaluationId, setEvaluationId] = useState('')
  const [enrollmentId, setEnrollmentId] = useState('')
  const [score, setScore] = useState('')
  const [gradeComments, setGradeComments] = useState('')
  const [attendanceDate, setAttendanceDate] = useState('')
  const queryClient = useQueryClient()

  const studentSectionsQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'student', 'sections'],
    queryFn: () => apiRequest<Section[]>('/my-academic/student/sections'),
    enabled: role === 'Student',
  })
  const teacherSectionsQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'teacher', 'sections'],
    queryFn: () => apiRequest<TeacherSection[]>('/my-academic/teacher/sections'),
    enabled: role === 'Teacher',
  })
  const guardianStudentsQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'guardian', 'students'],
    queryFn: () => apiRequest<LinkedStudent[]>('/my-academic/guardian/students'),
    enabled: role === 'Guardian',
  })
  const guardianStudents = guardianStudentsQ.data ?? []
  const activeStudentId = guardianStudents.some(student => student.id === studentId)
    ? studentId : guardianStudents[0]?.id ?? ''

  const guardianSectionsQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'guardian', activeStudentId, 'sections'],
    queryFn: () => apiRequest<Section[]>(`/my-academic/guardian/students/${activeStudentId}/sections`),
    enabled: role === 'Guardian' && !!activeStudentId,
  })
  const studentFinanceQ = useQuery({
    queryKey: ['my-finance', activeInstitutionId, 'student', 'statement'],
    queryFn: () => apiRequest<FinancialStatement>('/my-finance/student/statement'),
    enabled: role === 'Student',
  })
  const guardianFinanceQ = useQuery({
    queryKey: ['my-finance', activeInstitutionId, 'guardian', activeStudentId, 'statement'],
    queryFn: () => apiRequest<FinancialStatement>(`/my-finance/guardian/students/${activeStudentId}/statement`),
    enabled: role === 'Guardian' && !!activeStudentId,
  })

  const studentScheduleQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'student', 'schedule'],
    queryFn: () => apiRequest<MySchedule[]>('/my-academic/student/schedule'),
    enabled: role === 'Student',
  })
  const teacherScheduleQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'teacher', 'schedule'],
    queryFn: () => apiRequest<MySchedule[]>('/my-academic/teacher/schedule'),
    enabled: role === 'Teacher',
  })
  const guardianScheduleQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'guardian', activeStudentId, 'schedule'],
    queryFn: () => apiRequest<MySchedule[]>(`/my-academic/guardian/students/${activeStudentId}/schedule`),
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
    queryKey: ['my-academic', activeInstitutionId, role, activeStudentId, activeSectionId, 'results'],
    queryFn: () => apiRequest<StudentResult>(studentBase + '/results'),
    enabled: role !== 'Teacher' && !!activeSectionId && (role !== 'Guardian' || !!activeStudentId),
  })
  const attendanceQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, role, activeStudentId, activeSectionId, 'attendance'],
    queryFn: () => apiRequest<Attendance>(studentBase + '/attendance'),
    enabled: role !== 'Teacher' && !!activeSectionId && (role !== 'Guardian' || !!activeStudentId),
  })

  const teacherReportsQ = useQuery({
    queryKey: ['my-academic', activeInstitutionId, 'teacher', 'reports', teacherSectionsQ.data?.map(section => section.id).join('|')],
    queryFn: async () => {
      const sections = teacherSectionsQ.data ?? []
      return Promise.all(sections.map(async section => {
        const base = `/my-academic/teacher/sections/${section.id}`
        const [report, roster, evaluations] = await Promise.all([
          apiRequest<TeacherReport>(base + '/report'),
          apiRequest<RosterStudent[]>(base + '/roster'),
          apiRequest<TeacherEvaluation[]>(base + '/evaluations'),
        ])
        return { section, report, roster, evaluations }
      }))
    },
    enabled: role === 'Teacher' && !!teacherSectionsQ.data,
  })

  const linkedStudent = guardianStudents.find(student => student.id === activeStudentId)
  const activeTeacherReport = teacherReportsQ.data?.find(item => item.section.id === teacherSectionId)
  const attendanceMutation = useMutation({
    mutationFn: (input: { courseSectionId: string; enrollmentId: string; date: string; status: number }) =>
      apiRequest(`/my-academic/teacher/sections/${input.courseSectionId}/attendance`, {
        method: 'POST', body: JSON.stringify({ enrollmentId: input.enrollmentId, date: input.date, status: input.status }),
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['my-academic', activeInstitutionId, 'teacher'] }),
  })
  const gradeMutation = useMutation({
    mutationFn: (input: { courseSectionId: string; enrollmentId: string; evaluationId: string; score: number; comments: string | null }) =>
      apiRequest(`/my-academic/teacher/sections/${input.courseSectionId}/grades`, {
        method: 'POST', body: JSON.stringify(input),
      }),
    onSuccess: () => {
      setScore(''); setGradeComments('')
      queryClient.invalidateQueries({ queryKey: ['my-academic', activeInstitutionId, 'teacher'] })
    },
  })
  const isLoading = role === 'Student' ? studentSectionsQ.isPending || studentFinanceQ.isPending
    : role === 'Teacher' ? teacherSectionsQ.isPending
      : guardianStudentsQ.isPending || (!!activeStudentId && guardianSectionsQ.isPending) || (!!activeStudentId && guardianFinanceQ.isPending)
  const error = studentSectionsQ.error || teacherSectionsQ.error || guardianStudentsQ.error || guardianSectionsQ.error || resultsQ.error || attendanceQ.error || teacherReportsQ.error || studentFinanceQ.error || guardianFinanceQ.error

  const title = role === 'Student' ? 'Mi espacio académico' : role === 'Teacher' ? 'Mi espacio docente' : 'Portal de familias'
  const subtitle = role === 'Student' ? 'Consulta tus asignaturas, resultados y asistencia.' : role === 'Teacher' ? 'Consulta tus secciones, registra asistencia y captura calificaciones.' : 'Da seguimiento a la actividad académica de los estudiantes vinculados a tu cuenta.'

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
        {activeSectionId && <><section className="stats-grid"><Metric label="Resultado acumulado" value={resultsQ.data?.weightedScore == null ? '—' : `${resultsQ.data.weightedScore.toFixed(2)}%`} detail={resultsQ.data ? `${resultsQ.data.gradesCount} calificaciones publicadas` : 'Sin calificaciones publicadas'} /><Metric label="Asistencia" value={attendanceQ.data?.attendanceRate == null ? '—' : `${attendanceQ.data.attendanceRate.toFixed(1)}%`} detail={attendanceQ.data ? `${attendanceQ.data.presentCount} presentes · ${attendanceQ.data.absentCount} ausencias` : 'Sin registros de asistencia'} /><Metric label="Registros de asistencia" value={String(attendanceQ.data?.totalRecords ?? 0)} detail="En esta asignatura" /></section>{resultsQ.data && <EvaluationHistory evaluations={resultsQ.data.evaluations} />}</>}
      </> : <div className="students-empty"><div><BookOpen size={22} /></div><strong>Aún no tienes asignaturas asignadas</strong><p>Cuando la institución complete tu matrícula, tus asignaturas aparecerán aquí.</p></div>}
      <WeeklySchedule title="Mi horario semanal" items={studentScheduleQ.data} isLoading={studentScheduleQ.isPending} error={studentScheduleQ.error} />
      {studentFinanceQ.data && <FinancialSummary statement={studentFinanceQ.data} />}
    </>}

    {role === 'Teacher' && !isLoading && !error && <>
      {teacherSectionsQ.data?.length ? <div className="portal-report-list">{(teacherReportsQ.data ?? []).map(({ section, report, roster }) => <section className="students-form-panel" key={section.id}><div className="students-form-heading"><div><h2><SectionLabel section={section} /></h2><p>{section.code} · Capacidad {section.capacity}</p></div><span className="student-status student-status-active">Asignada</span></div><div className="stats-grid portal-inline-stats"><Metric label="Estudiantes activos" value={String(report.grades.activeStudentCount)} /><Metric label="Promedio del grupo" value={report.grades.classAverage == null ? '—' : `${report.grades.classAverage.toFixed(1)}%`} /><Metric label="Pendientes de notas" value={String(report.grades.studentsPendingGrades)} /><Metric label="Asistencia" value={report.attendance.attendanceRate == null ? '—' : `${report.attendance.attendanceRate.toFixed(1)}%`} /></div><div className="portal-teacher-tools"><div className="students-form-heading"><div><h3>Lista de estudiantes ({roster.length})</h3><p>Registra la asistencia directamente desde tu sección.</p></div><button type="button" className="secondary-button" onClick={() => { setTeacherSectionId(section.id); setEvaluationId(''); setEnrollmentId('') }}>Gestionar notas</button></div><label className="portal-date-field">Fecha de asistencia<input type="date" value={attendanceDate} onChange={event => setAttendanceDate(event.target.value)} /></label><div className="portal-roster">{roster.map(student => <div className="portal-roster-row" key={student.enrollmentId}><span>{student.firstName} {student.lastName}</span><div className="portal-attendance-actions">{['Presente', 'Ausente', 'Tarde', 'Justificado'].map((label, status) => <button key={label} type="button" disabled={attendanceMutation.isPending || !attendanceDate} onClick={() => attendanceMutation.mutate({ courseSectionId: section.id, enrollmentId: student.enrollmentId, date: attendanceDate, status })}>{label}</button>)}</div></div>)}</div></div></section>)}</div> : <div className="students-empty"><div><Users size={22} /></div><strong>No tienes secciones asignadas</strong><p>Cuando la institución te asigne una sección, aparecerá en este espacio.</p></div>}
      {teacherReportsQ.isPending && teacherSectionsQ.data?.length ? <div className="students-state">Cargando reportes de tus secciones…</div> : null}
      {activeTeacherReport && <section className="students-form-panel"><div className="students-form-heading"><div><h2>Registrar calificaciones</h2><p><SectionLabel section={activeTeacherReport.section} /> · Solo evaluaciones de esta sección</p></div></div>{activeTeacherReport.evaluations.filter(item => item.isActive).length ? <form className="portal-grade-form" onSubmit={event => { event.preventDefault(); if (evaluationId && enrollmentId && score !== '') gradeMutation.mutate({ courseSectionId: activeTeacherReport.section.id, evaluationId, enrollmentId, score: Number(score), comments: gradeComments || null }) }}><label>Evaluación<select required value={evaluationId} onChange={event => setEvaluationId(event.target.value)}><option value="">Selecciona una evaluación</option>{activeTeacherReport.evaluations.filter(item => item.isActive).map(item => <option key={item.id} value={item.id}>{item.name} · Máximo {item.maxScore}</option>)}</select></label><label>Estudiante<select required value={enrollmentId} onChange={event => setEnrollmentId(event.target.value)}><option value="">Selecciona un estudiante</option>{activeTeacherReport.roster.map(student => <option key={student.enrollmentId} value={student.enrollmentId}>{student.firstName} {student.lastName}</option>)}</select></label><label>Calificación<input required type="number" min="0" max={activeTeacherReport.evaluations.find(item => item.id === evaluationId)?.maxScore ?? 100} step="0.01" value={score} onChange={event => setScore(event.target.value)} /></label><label>Comentario (opcional)<input value={gradeComments} onChange={event => setGradeComments(event.target.value)} maxLength={500} /></label><button className="primary-button" type="submit" disabled={gradeMutation.isPending || !evaluationId || !enrollmentId || score === ''}><Save size={16} /> Guardar calificación</button></form> : <p className="students-state">Esta sección aún no tiene evaluaciones activas. Solicita que se creen desde la administración académica.</p>}{gradeMutation.error && <p className="students-error" role="alert">{gradeMutation.error instanceof Error ? gradeMutation.error.message : 'No fue posible guardar la calificación.'}</p>}</section>}
      <WeeklySchedule title="Mi horario docente" items={teacherScheduleQ.data} isLoading={teacherScheduleQ.isPending} error={teacherScheduleQ.error} />
      {attendanceMutation.error && <p className="students-error" role="alert">{attendanceMutation.error instanceof Error ? attendanceMutation.error.message : 'No fue posible registrar la asistencia.'}</p>}
    </>}

    {role === 'Guardian' && !isLoading && !error && <>
      {guardianStudentsQ.data?.length ? <>
        <section className="students-form-panel"><div className="students-form-heading"><div><h2>Estudiantes vinculados</h2><p>Solo aparecen vínculos aprobados por la institución.</p></div></div><div className="portal-section-list">{guardianStudentsQ.data.map(student => <button key={student.id} className={student.id === activeStudentId ? 'portal-section portal-section-active' : 'portal-section'} onClick={() => { setStudentId(student.id); setSectionId('') }}><Users size={17} /><span><strong>{student.firstName} {student.lastName}</strong><small>{student.relationship}{student.isPrimary ? ' · Tutor principal' : ''}</small></span></button>)}</div></section>
        {guardianSectionsQ.data?.length ? <><section className="students-form-panel"><div className="students-form-heading"><div><h2>Asignaturas de {linkedStudent?.firstName}</h2><p>Selecciona una asignatura para consultar sus resultados y asistencia.</p></div></div><div className="portal-section-list">{guardianSectionsQ.data.map(section => <button key={section.id} className={section.id === activeSectionId ? 'portal-section portal-section-active' : 'portal-section'} onClick={() => setSectionId(section.id)}><BookOpen size={17} /><span><strong><SectionLabel section={section} /></strong><small>{section.code}</small></span></button>)}</div></section>{activeSectionId && <><section className="stats-grid"><Metric label="Resultado acumulado" value={resultsQ.data?.weightedScore == null ? '—' : `${resultsQ.data.weightedScore.toFixed(2)}%`} detail={resultsQ.data ? `${resultsQ.data.gradesCount} calificaciones publicadas` : 'Sin calificaciones publicadas'} /><Metric label="Asistencia" value={attendanceQ.data?.attendanceRate == null ? '—' : `${attendanceQ.data.attendanceRate.toFixed(1)}%`} detail={attendanceQ.data ? `${attendanceQ.data.presentCount} presentes · ${attendanceQ.data.absentCount} ausencias` : 'Sin registros de asistencia'} /><Metric label="Registros de asistencia" value={String(attendanceQ.data?.totalRecords ?? 0)} detail="En esta asignatura" /></section>{resultsQ.data && <EvaluationHistory evaluations={resultsQ.data.evaluations} />}</>}</> : <div className="students-empty"><div><CalendarCheck2 size={22} /></div><strong>No hay asignaturas activas</strong><p>Este estudiante aún no tiene matrículas activas para consultar.</p></div>}
      </> : <div className="students-empty"><div><Users size={22} /></div><strong>No hay estudiantes vinculados</strong><p>Solicita a la institución que registre y apruebe el vínculo con tu cuenta de tutor.</p></div>}
      {activeStudentId && <WeeklySchedule title={`Horario de ${linkedStudent?.firstName ?? 'estudiante'}`} items={guardianScheduleQ.data} isLoading={guardianScheduleQ.isPending} error={guardianScheduleQ.error} />}
      {guardianFinanceQ.data && <FinancialSummary statement={guardianFinanceQ.data} />}
    </>}
  </div>
}
