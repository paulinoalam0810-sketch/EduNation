import { lazy, Suspense } from 'react'

const CourseSectionsPage = lazy(() => import('./CourseSectionsPage').then((module) => ({ default: module.CourseSectionsPage })))

export function CourseSectionsRoute() {
  return <Suspense fallback={<div className="students-state">Cargando secciones…</div>}><CourseSectionsPage /></Suspense>
}
