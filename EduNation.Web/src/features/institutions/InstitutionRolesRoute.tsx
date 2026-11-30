import { lazy, Suspense } from 'react'

const InstitutionRolesPage = lazy(() => import('./InstitutionRolesPage').then(module => ({ default: module.InstitutionRolesPage })))

export function InstitutionRolesRoute() {
  return <Suspense fallback={<div className="students-state">Cargando roles y permisos…</div>}><InstitutionRolesPage /></Suspense>
}
