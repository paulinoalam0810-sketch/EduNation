import { expect, test } from '@playwright/test'
import { clickLoginWithRateLimitRetry } from './auth-helpers'

const accounts = [
  { role: 'estudiante', email: 'E2E_STUDENT_EMAIL', password: 'E2E_STUDENT_PASSWORD' },
  { role: 'tutor', email: 'E2E_GUARDIAN_EMAIL', password: 'E2E_GUARDIAN_PASSWORD' },
] as const

for (const account of accounts) {
  test(`permite iniciar sesión con la cuenta real de ${account.role}`, async ({ page }) => {
    test.setTimeout(120_000)
    const email = process.env[account.email]
    const password = process.env[account.password]

    test.skip(!email || !password, `Configura ${account.email} y ${account.password} para ejecutar esta prueba de cuenta real`)

    page.on('response', async response => {
      if (response.url().includes('/auth/switch-institution') || response.url().includes('/auth/login')) {
        let details: unknown
        try {
          const body = await response.json()
          if (body && typeof body === 'object' && 'token' in body) {
            delete (body as { token?: string }).token
          }
          details = body
        } catch {
          details = 'Response body was not JSON'
        }
        console.log(`Auth response (${account.role}): ${response.status()} ${JSON.stringify(details)}`)
      }
    })

    await page.goto('/login')
    await page.getByLabel('Correo electrónico').fill(email!)
    await page.getByLabel('Contraseña').fill(password!)
    await clickLoginWithRateLimitRetry(page, page.getByRole('button', { name: /iniciar sesión/i }))

    const institutionSelect = page.getByLabel('Institución')
    await expect(institutionSelect).toBeVisible()
    await institutionSelect.selectOption({ label: 'EduNation Demo Academy (TEST-EDU-A)' })
    await clickLoginWithRateLimitRetry(page, page.getByRole('button', { name: /continuar/i }))

    await expect(page).toHaveURL(/\/$/)
    const dashboardHeading = account.role === 'estudiante' ? 'Mi espacio académico' : 'Portal de familias'
    await expect(page.getByRole('heading', { name: dashboardHeading, exact: true })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Miembros y accesos' })).toHaveCount(0)

    await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
    await expect(page).toHaveURL(/\/$/)
    await expect(page.getByRole('heading', { name: dashboardHeading, exact: true })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Miembros de la institución' })).toHaveCount(0)
  })
}
