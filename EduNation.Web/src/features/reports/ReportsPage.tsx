import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { FileSpreadsheet, FileText, Printer } from 'lucide-react'
import { apiRequest } from '../../services/api'
import { useAuth } from '../../app/auth-context'

type Period = { id: string; name: string; code: string; startDate: string; endDate: string; isActive: boolean }
type Academic = { academicPeriodId: string; activeCourseSections: number; activeEnrollments: number; activeStudents: number; enrollmentsWithPublishedGrades: number; enrollmentsPendingGrades: number; averageResult: number | null; highestResult: number | null; lowestResult: number | null }
type Attendance = { academicPeriodId: string; activeCourseSections: number; activeEnrollments: number; totalAttendanceRecords: number; present: number; absent: number; late: number; excused: number; attendanceRate: number | null }

const EMPTY_PERIODS: Period[] = []
const fmt = (value: number | null) => value == null ? '—' : value.toLocaleString('es-DO', { maximumFractionDigits: 2 })
const pct = (value: number | null) => value == null ? '—' : value.toFixed(1) + '%'
const escapeXml = (value: string | number) => String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&apos;')

function exportExcel(period: Period, academic: Academic, attendance: Attendance) {
  const sheets = [
    { name: 'Rendimiento', rows: [['Reporte académico', period.name], ['Indicador', 'Resultado'], ['Secciones activas', academic.activeCourseSections], ['Matrículas activas', academic.activeEnrollments], ['Estudiantes activos', academic.activeStudents], ['Con notas publicadas', academic.enrollmentsWithPublishedGrades], ['Pendientes de notas', academic.enrollmentsPendingGrades], ['Promedio general', academic.averageResult ?? 'Sin datos'], ['Resultado más alto', academic.highestResult ?? 'Sin datos'], ['Resultado más bajo', academic.lowestResult ?? 'Sin datos']] },
    { name: 'Asistencia', rows: [['Reporte de asistencia', period.name], ['Indicador', 'Resultado'], ['Secciones activas', attendance.activeCourseSections], ['Matrículas activas', attendance.activeEnrollments], ['Registros', attendance.totalAttendanceRecords], ['Presentes', attendance.present], ['Ausentes', attendance.absent], ['Tardanzas', attendance.late], ['Justificadas', attendance.excused], ['Tasa de asistencia', attendance.attendanceRate == null ? 'Sin datos' : attendance.attendanceRate + '%']] },
  ]
  const worksheets = sheets.map(sheet => {
    const rows = sheet.rows.map(row => '<Row>' + row.map(value => '<Cell><Data ss:Type="' + (typeof value === 'number' ? 'Number' : 'String') + '">' + escapeXml(value) + '</Data></Cell>').join('') + '</Row>').join('')
    return '<Worksheet ss:Name="' + sheet.name + '"><Table>' + rows + '</Table></Worksheet>'
  }).join('')
  const workbook = '<?xml version="1.0"?><Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">' + worksheets + '</Workbook>'
  const url = URL.createObjectURL(new Blob([workbook], { type: 'application/vnd.ms-excel;charset=utf-8' }))
  const link = document.createElement('a')
  link.href = url
  link.download = 'EduNation-reportes-' + (period.code || period.id) + '.xls'
  link.click()
  URL.revokeObjectURL(url)
}

export function ReportsPage() {
  const { user } = useAuth()
  const institutionId = user?.institutionId ?? ''
  const periodsQuery = useQuery({ queryKey: ['reports', institutionId, 'periods'], queryFn: () => apiRequest<Period[]>('/academic-periods') })
  const periods = periodsQuery.data ?? EMPTY_PERIODS
  const [periodId, setPeriodId] = useState('')
  const period = useMemo(() => periods.find(item => item.id === periodId) ?? periods.filter(item => item.isActive).sort((a, b) => b.startDate.localeCompare(a.startDate))[0] ?? periods[0] ?? null, [periods, periodId])
  const reportQuery = useQuery({
    queryKey: ['reports', institutionId, period?.id],
    enabled: !!period,
    queryFn: async () => {
      const [academic, attendance] = await Promise.all([
        apiRequest<Academic>('/reports/academic-periods/' + period!.id + '/academic'),
        apiRequest<Attendance>('/reports/academic-periods/' + period!.id + '/attendance'),
      ])
      return { academic, attendance }
    },
  })
  const data = reportQuery.data
  return <div className="students-page reports-page">
    <section className="students-heading reports-heading">
      <div><p className="eyebrow">ANÁLISIS INSTITUCIONAL</p><h1>Reportes académicos</h1><p className="students-subtitle">Indicadores de rendimiento y asistencia por período académico.</p></div>
      <div className="reports-actions">
        <button className="secondary-button" type="button" disabled={!data} onClick={() => window.print()}><Printer size={16} />Exportar PDF</button>
        <button className="primary-button" type="button" disabled={!data || !period} onClick={() => period && data && exportExcel(period, data.academic, data.attendance)}><FileSpreadsheet size={16} />Exportar Excel</button>
      </div>
    </section>
    <section className="students-form-panel reports-filter">
      <label>Período académico<select value={period?.id ?? ''} onChange={event => setPeriodId(event.target.value)} disabled={!periods.length}>
        {!periods.length && <option value="">No hay períodos disponibles</option>}
        {periods.map(item => <option key={item.id} value={item.id}>{item.name}{item.isActive ? ' · Activo' : ''}</option>)}
      </select></label>
      {period && <span>{new Date(period.startDate + 'T00:00:00').toLocaleDateString('es-DO')} – {new Date(period.endDate + 'T00:00:00').toLocaleDateString('es-DO')}</span>}
    </section>
    {periodsQuery.isPending && <p className="students-state">Cargando períodos académicos…</p>}
    {periodsQuery.isError && <p className="students-error" role="alert">{periodsQuery.error.message}</p>}
    {!periodsQuery.isPending && !periods.length && <div className="students-empty"><FileText size={24} /><strong>No hay períodos académicos</strong><p>Configura un período para generar reportes.</p></div>}
    {period && reportQuery.isPending && <p className="students-state">Generando reportes…</p>}
    {reportQuery.isError && <p className="students-error" role="alert">No se pudieron generar los reportes. Verifica los permisos de lectura de calificaciones y asistencia. {reportQuery.error.message}</p>}
    {period && data && <div className="reports-print-area">
      <header className="reports-print-title"><span>EduNation · Reporte institucional</span><h2>{period.name}</h2><small>Indicadores del período académico seleccionado</small></header>
      <section className="reports-section">
        <div className="reports-section-heading"><div><p className="eyebrow">RENDIMIENTO</p><h2>Resumen académico</h2></div><span>{data.academic.activeCourseSections} secciones</span></div>
        <div className="reports-metric-grid">
          <article><span>Estudiantes activos</span><strong>{fmt(data.academic.activeStudents)}</strong></article>
          <article><span>Matrículas activas</span><strong>{fmt(data.academic.activeEnrollments)}</strong></article>
          <article><span>Promedio general</span><strong>{pct(data.academic.averageResult)}</strong></article>
          <article><span>Calificaciones pendientes</span><strong>{fmt(data.academic.enrollmentsPendingGrades)}</strong></article>
        </div>
        <div className="reports-detail-grid"><div><span>Con notas publicadas</span><strong>{fmt(data.academic.enrollmentsWithPublishedGrades)}</strong></div><div><span>Resultado más alto</span><strong>{pct(data.academic.highestResult)}</strong></div><div><span>Resultado más bajo</span><strong>{pct(data.academic.lowestResult)}</strong></div></div>
      </section>
      <section className="reports-section">
        <div className="reports-section-heading"><div><p className="eyebrow">ASISTENCIA</p><h2>Resumen de asistencia</h2></div><span>{data.attendance.totalAttendanceRecords} registros</span></div>
        <div className="reports-metric-grid">
          <article><span>Tasa de asistencia</span><strong>{pct(data.attendance.attendanceRate)}</strong></article>
          <article><span>Presentes</span><strong>{fmt(data.attendance.present)}</strong></article>
          <article><span>Ausentes</span><strong>{fmt(data.attendance.absent)}</strong></article>
          <article><span>Tardanzas</span><strong>{fmt(data.attendance.late)}</strong></article>
        </div>
        <div className="reports-detail-grid"><div><span>Justificadas</span><strong>{fmt(data.attendance.excused)}</strong></div><div><span>Matrículas activas</span><strong>{fmt(data.attendance.activeEnrollments)}</strong></div><div><span>Secciones activas</span><strong>{fmt(data.attendance.activeCourseSections)}</strong></div></div>
      </section>
      <footer className="reports-print-footer">Documento generado por EduNation. Los indicadores reflejan los datos registrados y publicados en el período seleccionado.</footer>
    </div>}
  </div>
}
