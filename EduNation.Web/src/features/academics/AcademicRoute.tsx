import { lazy, Suspense } from 'react'

const AcademicPage = lazy(() => import('./AcademicPage').then((module) => ({ default: module.AcademicPage })))

export function AcademicRoute() {
  return <Suspense fallback={<div className="students-state">Cargando módulo…</div>}><AcademicPage /></Suspense>
}
