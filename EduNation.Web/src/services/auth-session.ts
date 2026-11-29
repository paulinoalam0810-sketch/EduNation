const institutionStorageKey = 'edunation.activeInstitutionId'

let accessToken: string | null = null

export function getAccessToken() {
  return accessToken
}

export function setAccessToken(token: string | null) {
  accessToken = token
}

export function getActiveInstitutionId() {
  return sessionStorage.getItem(institutionStorageKey)
}

export function setActiveInstitutionId(institutionId: string | null) {
  if (institutionId) sessionStorage.setItem(institutionStorageKey, institutionId)
  else sessionStorage.removeItem(institutionStorageKey)
}
