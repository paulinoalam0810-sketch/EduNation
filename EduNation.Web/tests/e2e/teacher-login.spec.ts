import { expect, test } from '@playwright/test'
import { clickLoginWithRateLimitRetry } from './auth-helpers'

test('permite iniciar sesión con la cuenta real de docente', async ({ page }) => {
  test.setTimeout(120_000)
  const email = process.env.E2E_TEACHER_EMAIL
  const password = process.env.E2E_TEACHER_PASSWORD

  test.skip(!email || !password, 'Configura E2E_TEACHER_EMAIL y E2E_TEACHER_PASSWORD para ejecutar esta prueba de cuenta real')

  page.on('response', async response => {
    if (response.url().includes('/auth/login') || response.url().includes('/auth/switch-institution')) {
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
      console.log(`Auth response: ${response.status()} ${response.url()} ${JSON.stringify(details)}`)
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
  await expect(page.getByRole('heading', { name: 'Mi espacio docente', exact: true })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Miembros y accesos' })).toHaveCount(0)

  await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
  await expect(page).toHaveURL(/\/$/)
  await expect(page.getByRole('heading', { name: 'Mi espacio docente', exact: true })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Miembros de la institución' })).toHaveCount(0)
})
