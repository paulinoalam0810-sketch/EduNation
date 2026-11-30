import { apiRequest } from '../../services/api'

export type InstitutionProfile = {
  id: string
  name: string
  code: string
  contactEmail: string | null
  phone: string | null
  website: string | null
  address: string | null
  city: string | null
  province: string | null
  country: string | null
  createdAt: string
  isActive: boolean
}

export type UpdateInstitutionProfileInput = Pick<
  InstitutionProfile,
  'name' | 'contactEmail' | 'phone' | 'website' | 'address' | 'city' | 'province' | 'country'
>

export const getInstitutionProfile = (institutionId: string) =>
  apiRequest<InstitutionProfile>(`/institutions/${institutionId}`)

export const updateInstitutionProfile = (institutionId: string, input: UpdateInstitutionProfileInput) =>
  apiRequest<InstitutionProfile>(`/institutions/${institutionId}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  })
