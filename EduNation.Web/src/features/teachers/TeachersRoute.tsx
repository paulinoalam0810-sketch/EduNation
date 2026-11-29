import { lazy, Suspense } from 'react'

const TeachersPage = lazy(() => import('./TeachersPage').then((module) => ({ default: module.TeachersPage })))

export function TeachersRoute() {
  return <Suspense fallback={<div className="students-state">Cargando módulo…</div>}><TeachersPage /></Suspense>
}
