import { lazy, Suspense } from 'react'

const SettingsPage = lazy(() => import('./InstitutionAcademicSettingsPage').then((module) => ({ default: module.InstitutionAcademicSettingsPage })))

export function InstitutionAcademicSettingsRoute() {
  return <Suspense fallback={<div className="students-state">Cargando estructura académica…</div>}><SettingsPage /></Suspense>
}
