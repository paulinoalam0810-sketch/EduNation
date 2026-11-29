import { lazy, Suspense } from 'react'

const InstitutionMembersPage = lazy(() => import('./InstitutionMembersPage').then(module => ({ default: module.InstitutionMembersPage })))

export function InstitutionMembersRoute() {
  return <Suspense fallback={<div className="students-state">Cargando módulo…</div>}><InstitutionMembersPage /></Suspense>
}
