import { expect, test } from '@playwright/test'
import { clickLoginWithRateLimitRetry } from './auth-helpers'

test('permite iniciar sesión con la cuenta real de docente', async ({ page }) => {
  test.setTimeout(120_000)
  const email = process.env.E2E_TEACHER_EMAIL
  const password = process.env.E2E_TEACHER_PASSWORD

  expect(email, 'Define E2E_TEACHER_EMAIL').toBeTruthy()
  expect(password, 'Define E2E_TEACHER_PASSWORD').toBeTruthy()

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
  await expect(page.getByRole('heading', { name: /bienvenido a edunation/i })).toBeVisible()
})
