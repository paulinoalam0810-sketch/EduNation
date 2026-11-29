import { lazy, Suspense } from 'react'

const StudentsPage = lazy(() => import('./StudentsPage').then((module) => ({ default: module.StudentsPage })))

export function StudentsRoute() {
  return <Suspense fallback={<div className="students-state">Cargando módulo…</div>}><StudentsPage /></Suspense>
}
