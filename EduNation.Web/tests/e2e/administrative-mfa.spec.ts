import { createHmac } from 'node:crypto'
import { expect, test, type Page } from '@playwright/test'
import { installAuthRateLimitRetry } from './auth-helpers'

const password = 'EduNationTest2026!'
const institutionLabel = 'EduNation Demo Academy (TEST-EDU-A)'
const expectWithRateLimitWait = expect.configure({ timeout: 90_000 })

const administrativeAccounts = [
  {
    title: 'propietario institucional',
    email: 'owner@edunation.test',
    requiresInstitution: true,
  },
  {
    title: 'coordinador',
    email: 'coordinator@edunation.test',
    requiresInstitution: true,
  },
  {
    title: 'SuperAdmin',
    email: 'superadmin@edunation.test',
    requiresInstitution: false,
  },
] as const

function authenticatorCode(secret: string) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  const normalized = secret.replace(/=+$/g, '').toUpperCase()
  let bits = ''
  const key: number[] = []

  for (const character of normalized) {
    const value = alphabet.indexOf(character)
    if (value < 0) throw new Error('The MFA setup response contained an invalid Base32 key.')
    bits += value.toString(2).padStart(5, '0')
    while (bits.length >= 8) {
      key.push(Number.parseInt(bits.slice(0, 8), 2))
      bits = bits.slice(8)
    }
  }

  const counter = BigInt(Math.floor(Date.now() / 30_000))
  const counterBuffer = Buffer.alloc(8)
  counterBuffer.writeBigUInt64BE(counter)
  const digest = createHmac('sha1', Buffer.from(key)).update(counterBuffer).digest()
  const offset = digest[digest.length - 1] & 0x0f
  const binaryCode = ((digest[offset] & 0x7f) << 24)
    | ((digest[offset + 1] & 0xff) << 16)
    | ((digest[offset + 2] & 0xff) << 8)
    | (digest[offset + 3] & 0xff)

  return String(binaryCode % 1_000_000).padStart(6, '0')
}

async function completeMfaSetupAndLogin(
  page: Page,
  email: string,
  requiresInstitution: boolean,
) {
  page.setDefaultTimeout(90_000)
  const setupResponsePromise = page.waitForResponse(
    response => response.url().includes('/api/auth/mfa/setup')
      && response.request().method() === 'POST',
  )

  await page.goto('/login')
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña').fill(password)
  await page.getByRole('button', { name: /iniciar sesión/i }).click()

  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Protege tu cuenta' })).toBeVisible()
  const setupResponse = await setupResponsePromise
  expect(setupResponse.ok()).toBeTruthy()
  const setup = await setupResponse.json() as { sharedKey: string }

  expect(setup.sharedKey).toBeTruthy()
  await page.getByLabel('Código de verificación').fill(authenticatorCode(setup.sharedKey))
  await page.getByRole('button', { name: /activar protección/i }).click()

  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Guarda tus códigos' })).toBeVisible()
  await expectWithRateLimitWait(page.locator('.recovery-codes code')).toHaveCount(10)

  await page.getByLabel('Código actual de tu aplicación autenticadora')
    .fill(authenticatorCode(setup.sharedKey))
  await page.getByRole('button', { name: /continuar al acceso/i }).click()

  if (requiresInstitution) {
    await expectWithRateLimitWait(page.getByLabel('Institución')).toBeVisible()
    await page.getByLabel('Institución').selectOption({ label: institutionLabel })
    await page.getByLabel('Código de autenticación').fill(authenticatorCode(setup.sharedKey))
    await page.getByRole('button', { name: /continuar/i }).click()
  }

  await expectWithRateLimitWait(page).toHaveURL(/\/$/)
  await expectWithRateLimitWait(page.getByRole('heading', { name: /bienvenido a edunation/i })).toBeVisible()
}

for (const account of administrativeAccounts) {
  test(`exige MFA y permite acceder con la cuenta de ${account.title}`, async ({ page }) => {
    test.setTimeout(240_000)
    await installAuthRateLimitRetry(page)
    await completeMfaSetupAndLogin(page, account.email, account.requiresInstitution)
  })
}
