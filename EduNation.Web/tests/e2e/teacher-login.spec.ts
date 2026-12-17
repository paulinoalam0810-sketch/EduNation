import { createHmac } from 'node:crypto'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import { expect, test, type Page } from '@playwright/test'
import { clickLoginWithRateLimitRetry } from './auth-helpers'

const expectWithRateLimitWait = expect.configure({ timeout: 90_000 })
const vaultScript = process.env.E2E_MFA_VAULT_SCRIPT
  ?? join(process.env.LOCALAPPDATA ?? '', 'EduNation-MFA', 'edunation-mfa.ps1')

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

function saveAuthenticatorSecret(alias: string, secret: string) {
  execFileSync('powershell.exe', [
    '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
    '-File', vaultScript, '-Action', 'SetSecret', '-Name', alias,
  ], {
    encoding: 'utf8',
    env: { ...process.env, EDUNATION_SECRET_INPUT: secret },
    stdio: ['ignore', 'pipe', 'pipe'],
  })
}

function storedAuthenticatorCode(alias: string) {
  const output = execFileSync('powershell.exe', [
    '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
    '-File', vaultScript, '-Action', 'Code', '-Name', alias,
  ], { encoding: 'utf8' }).trim()
  if (!/^\d{6}$/.test(output)) throw new Error('The local MFA vault did not return a valid code for ' + alias + '.')
  return output
}

async function installMfaSetupRateLimitRetry(page: Page) {
  await page.route('**/api/auth/mfa/setup', async route => {
    let response = await route.fetch()
    if (response.status() === 429) {
      await page.waitForTimeout(65_000)
      response = await route.fetch()
    }
    await route.fulfill({ response })
  })
}

async function activateMfaWithRateLimitRetry(page: Page, sharedKey: string) {
  const codeInput = page.getByPlaceholder('Código de 6 dígitos')
  const activateButton = page.getByRole('button', { name: /activar protección/i })

  for (let attempt = 0; attempt < 2; attempt += 1) {
    await codeInput.fill(authenticatorCode(sharedKey))
    const responsePromise = page.waitForResponse(
      response => response.url().includes('/api/auth/mfa/enable')
        && response.request().method() === 'POST',
      { timeout: 20_000 },
    )
    await activateButton.click()
    const response = await responsePromise

    if (response.status() === 429 && attempt === 0) {
      await page.waitForTimeout(65_000)
      continue
    }

    if (!response.ok()) {
      const payload = await response.json().catch(() => null) as { error?: string } | null
      throw new Error(`MFA activation failed (${response.status()}): ${payload?.error ?? 'Unknown API error'}`)
    }

    return
  }

  throw new Error('MFA activation remained rate-limited after one 65-second retry.')
}

async function completeMfaSetupOrLogin(page: Page, email: string) {
  page.setDefaultTimeout(90_000)
  const alias = email.split('@')[0]
  const setupHeading = page.getByRole('heading', { name: 'Protege tu cuenta' })
  const mfaInput = page.getByPlaceholder('Código de 6 dígitos')
  await expectWithRateLimitWait(setupHeading.or(mfaInput).first()).toBeVisible()

  if (await setupHeading.isVisible()) {
    const sharedKey = await page.locator('.auth-form input[readonly]').inputValue()
    expect(sharedKey).toBeTruthy()
    saveAuthenticatorSecret(alias, sharedKey)
    await activateMfaWithRateLimitRetry(page, sharedKey)
    await expectWithRateLimitWait(page.getByRole('heading', { name: 'Guarda tus códigos' })).toBeVisible()
    await expectWithRateLimitWait(page.locator('.recovery-codes code')).toHaveCount(10)
    await page.getByPlaceholder('Código de 6 dígitos').fill(storedAuthenticatorCode(alias))
    await page.getByRole('button', { name: /continuar al acceso/i }).click()
  } else {
    await mfaInput.fill(storedAuthenticatorCode(alias))
    await clickLoginWithRateLimitRetry(page, page.getByRole('button', { name: /iniciar sesión/i }))
  }
}

test('permite iniciar sesión con la cuenta de docente y protege sus permisos sensibles con MFA', async ({ page }) => {
  test.setTimeout(300_000)
  const email = process.env.E2E_TEACHER_EMAIL
  const password = process.env.E2E_TEACHER_PASSWORD

  test.skip(!email || !password, 'Configura E2E_TEACHER_EMAIL y E2E_TEACHER_PASSWORD para ejecutar esta prueba de cuenta real')

  page.on('response', async response => {
    if (response.url().includes('/auth/login') || response.url().includes('/auth/switch-institution')) {
      let details: unknown
      try {
        const body = await response.json()
        if (body && typeof body === 'object' && 'token' in body) delete (body as { token?: string }).token
        details = body
      } catch {
        details = 'Response body was not JSON'
      }
      console.log(`Auth response: ${response.status()} ${response.url()} ${JSON.stringify(details)}`)
    }
  })

  await installMfaSetupRateLimitRetry(page)
  await page.goto('/login')
  await page.getByLabel('Correo electrónico').fill(email!)
  await page.getByLabel('Contraseña').fill(password!)
  await clickLoginWithRateLimitRetry(page, page.getByRole('button', { name: /iniciar sesión/i }))

  const institutionSelect = page.getByLabel('Institución')
  await expect(institutionSelect).toBeVisible()
  await institutionSelect.selectOption({ label: 'EduNation Demo Academy (TEST-EDU-A)' })
  await clickLoginWithRateLimitRetry(page, page.getByRole('button', { name: /continuar/i }))
  await completeMfaSetupOrLogin(page, email!)

  await expectWithRateLimitWait(page).toHaveURL('http://127.0.0.1:5173/')
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Mi espacio docente', exact: true })).toBeVisible()
  await expectWithRateLimitWait(page.getByRole('link', { name: 'Miembros y accesos' })).toHaveCount(0)

  await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
  await expectWithRateLimitWait(page).toHaveURL('http://127.0.0.1:5173/')
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Mi espacio docente', exact: true })).toBeVisible()
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros de la institución' })).toHaveCount(0)
})
