import { lazy, Suspense } from 'react'
const EnrollmentsPage = lazy(() => import('./EnrollmentsPage').then((module) => ({ default: module.EnrollmentsPage })))
export function EnrollmentsRoute() {
  return <Suspense fallback={<div className="students-state">Cargando matrículas…</div>}><EnrollmentsPage /></Suspense>
}
