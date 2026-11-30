import { lazy, Suspense } from 'react'

const InstitutionSettingsPage = lazy(() => import('./InstitutionSettingsPage').then(module => ({ default: module.InstitutionSettingsPage })))

export function InstitutionSettingsRoute() {
  return <Suspense fallback={<div className="students-state">Cargando configuración institucional…</div>}><InstitutionSettingsPage /></Suspense>
}
