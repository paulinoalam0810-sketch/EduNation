import { lazy, Suspense } from 'react'
const AttendancePage = lazy(() => import('./AttendancePage').then((module) => ({ default: module.AttendancePage })))
export function AttendanceRoute() {
  return <Suspense fallback={<div className="students-state">Cargando asistencia…</div>}><AttendancePage /></Suspense>
}
