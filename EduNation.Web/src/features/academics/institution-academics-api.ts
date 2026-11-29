import { apiRequest } from '../../services/api'

export type Campus = { id: string; code: string; name: string; address: string | null; isMain: boolean; isActive: boolean }
export type CampusInput = { code: string; name: string; address: string | null; isMain: boolean }
export type StandardLevel = { id: string; code: string; defaultName: string; sortOrder: number; isStandard: boolean }
export type InstitutionLevel = { id: string; standardLevelId: string | null; code: string; displayName: string; sortOrder: number; isEnabled: boolean; isCustom: boolean }
export type EducationGrade = { id: string; institutionEducationLevelId: string; code: string; name: string; sortOrder: number; isActive: boolean }
export type GradeInput = { code: string; name: string; sortOrder: number }
export type SubjectCatalogItem = { id: string; code: string; name: string; description: string | null; isActive: boolean }
export type InstitutionSubject = { id: string; subjectCatalogItemId: string; displayName: string; isEnabled: boolean }

const root = '/academic-administration'
export const getCampuses = () => apiRequest<Campus[]>(root + '/campuses')
export const createCampus = (input: CampusInput) => apiRequest<Campus>(root + '/campuses', { method: 'POST', body: JSON.stringify(input) })
export const updateCampus = (id: string, input: CampusInput) => apiRequest<Campus>(root + '/campuses/' + id, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateCampus = (id: string) => apiRequest<void>(root + '/campuses/' + id, { method: 'DELETE' })

export const getStandardLevels = () => apiRequest<StandardLevel[]>(root + '/education-levels/standard')
export const getInstitutionLevels = () => apiRequest<InstitutionLevel[]>(root + '/education-levels')
export const createInstitutionLevel = (input: { standardLevelId: string | null; code: string; displayName: string; sortOrder: number; isCustom: boolean }) =>
  apiRequest<InstitutionLevel>(root + '/education-levels', { method: 'POST', body: JSON.stringify(input) })
export const renameInstitutionLevel = (id: string, displayName: string) =>
  apiRequest<InstitutionLevel>(root + '/education-levels/' + id + '/name', { method: 'PATCH', body: JSON.stringify({ displayName }) })
export const setInstitutionLevelEnabled = (id: string, enabled: boolean) =>
  apiRequest<InstitutionLevel>(root + '/education-levels/' + id + '/enabled', { method: 'PATCH', body: JSON.stringify({ enabled }) })
export const getEducationGrades = (levelId: string) => apiRequest<EducationGrade[]>(root + '/education-levels/' + levelId + '/grades')
export const createEducationGrade = (levelId: string, input: GradeInput) =>
  apiRequest<EducationGrade>(root + '/education-levels/' + levelId + '/grades', { method: 'POST', body: JSON.stringify(input) })
export const updateEducationGrade = (id: string, input: GradeInput) =>
  apiRequest<EducationGrade>(root + '/grades/' + id, { method: 'PUT', body: JSON.stringify(input) })
export const deactivateEducationGrade = (id: string) => apiRequest<void>(root + '/grades/' + id, { method: 'DELETE' })

export const getSubjectCatalog = () => apiRequest<SubjectCatalogItem[]>(root + '/subjects/catalog')
export const getInstitutionSubjectsAdmin = () => apiRequest<InstitutionSubject[]>(root + '/subjects')
export const enableInstitutionSubject = (subjectCatalogItemId: string, displayName: string) =>
  apiRequest<InstitutionSubject>(root + '/subjects', { method: 'POST', body: JSON.stringify({ subjectCatalogItemId, displayName }) })
export const renameInstitutionSubject = (id: string, name: string) =>
  apiRequest<InstitutionSubject>(root + '/subjects/' + id + '/name', { method: 'PATCH', body: JSON.stringify(name) })
export const setInstitutionSubjectEnabled = (id: string, enabled: boolean) =>
  apiRequest<InstitutionSubject>(root + '/subjects/' + id + '/enabled', { method: 'PATCH', body: JSON.stringify(enabled) })
export const requestNewSubject = (proposedName: string, description: string | null) =>
  apiRequest<unknown>(root + '/subjects/requests', { method: 'POST', body: JSON.stringify({ proposedName, description }) })
