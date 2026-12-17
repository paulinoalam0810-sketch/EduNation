import { createHmac } from 'node:crypto'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import { expect, test, type Page } from '@playwright/test'
import { installAuthRateLimitRetry } from './auth-helpers'

const password = process.env.E2E_TEST_PASSWORD ?? ''
const institutionLabel = 'EduNation Demo Academy (TEST-EDU-A)'
const expectWithRateLimitWait = expect.configure({ timeout: 90_000 })

const administrativeAccounts = [
  {
    title: 'propietario institucional',
    email: 'owner@edunation.test',
    requiresInstitution: true,
  },
  {
    title: 'administrador',
    email: 'admin@edunation.test',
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

const vaultScript = process.env.E2E_MFA_VAULT_SCRIPT
  ?? join(process.env.LOCALAPPDATA ?? '', 'EduNation-MFA', 'edunation-mfa.ps1')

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
  if (!/^\d{6}$/.test(output)) {
    throw new Error('The local MFA vault did not return a valid code for ' + alias + '.')
  }
  return output
}

async function completeMfaSetupAndLogin(
  page: Page,
  email: string,
  requiresInstitution: boolean,
) {
  page.setDefaultTimeout(90_000)
  const alias = email.split('@')[0]

  await page.goto('/login')
  await page.getByPlaceholder('nombre@institucion.edu').fill(email)
  await page.getByPlaceholder('Tu contraseña').fill(password)
  await page.getByRole('button', { name: /iniciar sesión/i }).click()

  if (requiresInstitution) {
    await expectWithRateLimitWait(page.locator('.auth-form select')).toBeVisible()
    await page.locator('.auth-form select').selectOption({ label: institutionLabel })
    await page.getByRole('button', { name: /continuar/i }).click()
  }

  const setupHeading = page.getByRole('heading', { name: 'Protege tu cuenta' })
  const mfaInput = page.getByPlaceholder('Código de 6 dígitos')
  await expectWithRateLimitWait(setupHeading.or(mfaInput).first()).toBeVisible()

  if (await setupHeading.isVisible()) {
    const sharedKey = await page.locator('.auth-form input[readonly]').inputValue()
    expect(sharedKey).toBeTruthy()
    saveAuthenticatorSecret(alias, sharedKey)

    await page.getByPlaceholder('Código de 6 dígitos').fill(authenticatorCode(sharedKey))
    await page.getByRole('button', { name: /activar protección/i }).click()

    await expectWithRateLimitWait(page.getByRole('heading', { name: 'Guarda tus códigos' })).toBeVisible()
    await expectWithRateLimitWait(page.locator('.recovery-codes code')).toHaveCount(10)
    await page.getByPlaceholder('Código de 6 dígitos')
      .fill(storedAuthenticatorCode(alias))
    await page.getByRole('button', { name: /continuar al acceso/i }).click()
  } else {
    await mfaInput.fill(storedAuthenticatorCode(alias))
    await page.getByRole('button', { name: /iniciar sesión/i }).click()
  }

  await expectWithRateLimitWait(page).toHaveURL('http://127.0.0.1:5173/')
  await expectWithRateLimitWait(page.getByRole('heading', { name: /bienvenido a edunation/i })).toBeVisible()
}
async function verifyInstitutionMemberAdministration(page: Page) {
  await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros y accesos' })).toBeVisible()
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros de la institución' })).toBeVisible()
  await expectWithRateLimitWait(page.getByRole('heading', { name: 'Transferir propiedad' })).toBeVisible()
  await expectWithRateLimitWait(page.getByLabel('Nuevo Owner')).toBeVisible()

  const studentEmail = 'student@edunation.test'
  const studentRow = page.getByRole('row', { name: new RegExp(studentEmail, 'i') })
  await expectWithRateLimitWait(studentRow).toBeVisible()

  await studentRow.getByRole('button', { name: `Administrar roles de ${studentEmail}` }).click()
  const studentRole = page.locator('.institution-role-option').filter({ hasText: 'Student' }).locator('input')
  const teacherRole = page.locator('.institution-role-option').filter({ hasText: 'Teacher' }).locator('input')
  const ownerRole = page.locator('.institution-role-option').filter({ hasText: 'Owner' }).locator('input')
  await expectWithRateLimitWait(ownerRole).toBeDisabled()
  await expectWithRateLimitWait(studentRole).toBeChecked()
  await expectWithRateLimitWait(page.locator('.institution-role-option input[type="radio"]')).toHaveCount(6)
  await expectWithRateLimitWait(page.locator('.institution-role-option input[type="radio"]:checked')).toHaveCount(1)
  await teacherRole.check()
  await expectWithRateLimitWait(teacherRole).toBeChecked()
  await expectWithRateLimitWait(studentRole).not.toBeChecked()
  await expectWithRateLimitWait(page.locator('.institution-role-option input[type="radio"]:checked')).toHaveCount(1)
  await page.getByRole('button', { name: 'Guardar rol' }).click()
  await expectWithRateLimitWait(page.getByRole('dialog')).toBeHidden()
  await expectWithRateLimitWait(studentRow).toContainText('Teacher')
  await expectWithRateLimitWait(studentRow).not.toContainText('Student')

  await studentRow.getByRole('button', { name: `Administrar roles de ${studentEmail}` }).click()
  const restoreStudentRole = page.locator('.institution-role-option').filter({ hasText: 'Student' }).locator('input')
  const removeTeacherRole = page.locator('.institution-role-option').filter({ hasText: 'Teacher' }).locator('input')
  await restoreStudentRole.check()
  await expectWithRateLimitWait(restoreStudentRole).toBeChecked()
  await expectWithRateLimitWait(removeTeacherRole).not.toBeChecked()
  await expectWithRateLimitWait(page.locator('.institution-role-option input[type="radio"]:checked')).toHaveCount(1)
  await page.getByRole('button', { name: 'Guardar rol' }).click()
  await expectWithRateLimitWait(studentRow).toContainText('Student')
  await expectWithRateLimitWait(studentRow).not.toContainText('Teacher')

  page.once('dialog', dialog => dialog.accept())
  await studentRow.getByRole('button', { name: `Suspender ${studentEmail}` }).click()
  await expectWithRateLimitWait(studentRow).toContainText('Suspendido')

  page.once('dialog', dialog => dialog.accept())
  await studentRow.getByRole('button', { name: `Reactivar ${studentEmail}` }).click()
  await expectWithRateLimitWait(studentRow).toContainText('Activo')

  const invitationEmail = `brave-e2e-${Date.now()}@edunation.test`
  await page.getByPlaceholder('persona@correo.com').fill(invitationEmail)
  await page.getByLabel('Rol institucional').selectOption({ label: 'Teacher' })
  await page.getByRole('button', { name: 'Crear invitación' }).click()
  await expectWithRateLimitWait(page.getByRole('status')).toContainText('Invitación creada')
  const invitationRow = page.getByRole('row', { name: new RegExp(invitationEmail, 'i') })
  await expectWithRateLimitWait(invitationRow).toContainText('Pendiente')

  page.once('dialog', dialog => dialog.accept())
  await invitationRow.getByRole('button', { name: `Revocar invitación a ${invitationEmail}` }).click()
  await expectWithRateLimitWait(invitationRow).toContainText('Revocada')
}

for (const account of administrativeAccounts) {
  test(`exige MFA y permite acceder con la cuenta de ${account.title}`, async ({ page }) => {
    test.setTimeout(300_000)
    await installAuthRateLimitRetry(page)
    await completeMfaSetupAndLogin(page, account.email, account.requiresInstitution)

    if (account.email === 'owner@edunation.test') {
      await verifyInstitutionMemberAdministration(page)
    } else if (account.email === 'admin@edunation.test') {
      await expectWithRateLimitWait(page.getByRole('link', { name: 'Miembros y accesos' })).toBeVisible()
      await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
      await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros y accesos' })).toBeVisible()
      await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros de la institución' })).toBeVisible()
      await expectWithRateLimitWait(page.getByRole('heading', { name: 'Transferir propiedad' })).toHaveCount(0)
    } else if (account.email === 'superadmin@edunation.test') {
      await page.evaluate(() => { window.history.pushState({}, '', '/superadmin'); window.dispatchEvent(new PopStateEvent('popstate')) })
      await expect(page.getByRole('heading', { name: 'Panel SuperAdmin' })).toBeVisible()
      await expect(page.getByRole('heading', { name: 'Instituciones' })).toBeVisible()
      await expect(page.getByRole('heading', { name: 'Accesos temporales de SuperAdmin' })).toBeVisible()
      await expect(page.getByRole('heading', { name: /Auditor/ })).toBeVisible()
    } else if (account.email === 'coordinator@edunation.test') {
      if (process.env.E2E_EXPECT_ADMIN === 'true') {
        await expectWithRateLimitWait(page.getByRole('link', { name: 'Miembros y accesos' })).toBeVisible()
        await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
        await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros y accesos' })).toBeVisible()
        await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros de la institución' })).toBeVisible()
        await expectWithRateLimitWait(page.getByRole('heading', { name: 'Transferir propiedad' })).toHaveCount(0)
      } else {
        await expectWithRateLimitWait(page.getByRole('link', { name: 'Miembros y accesos' })).toHaveCount(0)
        await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
        await expectWithRateLimitWait(page.getByRole('alert')).toContainText('Tu rol no tiene permisos', { timeout: 90_000 })
        await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros de la institución' })).toHaveCount(0)
      }
    }
  })
}

test('transfiere y recupera la propiedad sin acumular roles', async ({ browser }) => {
  test.setTimeout(300_000)
  const ownerContext = await browser.newContext()
  const coordinatorContext = await browser.newContext()
  const ownerPage = await ownerContext.newPage()
  const coordinatorPage = await coordinatorContext.newPage()

  async function openMembers(page: Page) {
    await page.evaluate(() => { window.history.pushState({}, '', '/institution/members'); window.dispatchEvent(new PopStateEvent('popstate')) })
    await expectWithRateLimitWait(page.getByRole('heading', { name: 'Miembros y accesos' })).toBeVisible()
    await expectWithRateLimitWait(page.getByRole('heading', { name: 'Transferir propiedad' })).toBeVisible()
  }

  async function selectNewOwnerAndTransfer(page: Page, email: string) {
    const ownerSelect = page.getByLabel('Nuevo Owner')
    const option = ownerSelect.locator('option').filter({ hasText: email })
    const value = await option.getAttribute('value')
    expect(value).toBeTruthy()
    await ownerSelect.selectOption(value!)
    page.once('dialog', dialog => dialog.accept())
    await page.getByRole('button', { name: 'Transferir propiedad' }).click()
    await expectWithRateLimitWait(page.getByRole('status')).toContainText('La propiedad fue transferida')
  }

  try {
    await installAuthRateLimitRetry(ownerPage)
    await completeMfaSetupAndLogin(ownerPage, 'owner@edunation.test', true)
    await openMembers(ownerPage)

    await selectNewOwnerAndTransfer(ownerPage, 'coordinator@edunation.test')


    await installAuthRateLimitRetry(coordinatorPage)
    await completeMfaSetupAndLogin(coordinatorPage, 'coordinator@edunation.test', true)
    await openMembers(coordinatorPage)
    const coordinatorMembersTable = coordinatorPage.locator('.institution-members-table')
    const formerOwnerRow = coordinatorMembersTable.getByRole('row', { name: /owner@edunation\.test/i })
    const newOwnerRow = coordinatorMembersTable.getByRole('row', { name: /coordinator@edunation\.test/i })
    await expectWithRateLimitWait(formerOwnerRow).toContainText('Admin')
    await expectWithRateLimitWait(formerOwnerRow).not.toContainText('Owner')
    await expectWithRateLimitWait(newOwnerRow).toContainText('Owner')
    await selectNewOwnerAndTransfer(coordinatorPage, 'owner@edunation.test')


  } finally {
    await ownerContext.close()
    await coordinatorContext.close()
  }
})

test('permite crear, recibir y responder conversaciones entre miembros de la institución', async ({ browser }) => {
  test.setTimeout(300_000)
  const ownerContext = await browser.newContext()
  const adminContext = await browser.newContext()
  const ownerPage = await ownerContext.newPage()
  const adminPage = await adminContext.newPage()
  const subject = `Prueba de mensajería ${Date.now()}`
  const initialMessage = 'Mensaje inicial de validación de mensajería.'
  const replyMessage = 'Respuesta de validación recibida correctamente.'

  try {
    await installAuthRateLimitRetry(ownerPage)
    await completeMfaSetupAndLogin(ownerPage, 'owner@edunation.test', true)
    await ownerPage.goto('/messages')
    await expectWithRateLimitWait(ownerPage.getByRole('heading', { name: 'Mensajería' })).toBeVisible()

    await ownerPage.getByRole('button', { name: /Nuevo mensaje/i }).click()
    await ownerPage.getByLabel('Asunto').fill(subject)
    const recipientResponse = ownerPage.waitForResponse(response => {
      const url = new URL(response.url())
      return url.pathname.endsWith('/api/messages/recipients')
        && url.searchParams.get('search') === 'admin@edunation.test'
        && response.request().method() === 'GET'
    })
    await ownerPage.getByLabel('Buscar destinatarios').fill('admin@edunation.test')
    const recipientsResponse = await recipientResponse
    expect(recipientsResponse.status()).toBe(200)
    const recipients = await recipientsResponse.json() as Array<{ email: string }>
    expect(recipients.some(item => item.email === 'admin@edunation.test')).toBe(true)
    const recipient = ownerPage.locator('.messages-recipient').filter({ hasText: 'admin@edunation.test' })
    await expectWithRateLimitWait(recipient).toBeVisible()
    await recipient.locator('input[type="checkbox"]').check()
    await ownerPage.getByLabel('Mensaje').fill(initialMessage)
    await ownerPage.getByRole('button', { name: /Enviar mensaje/i }).click()
    await expectWithRateLimitWait(ownerPage.getByRole('heading', { name: subject })).toBeVisible()
    await expectWithRateLimitWait(ownerPage.getByText(initialMessage, { exact: true })).toBeVisible()

    await installAuthRateLimitRetry(adminPage)
    await completeMfaSetupAndLogin(adminPage, 'admin@edunation.test', true)
    await adminPage.goto('/messages')
    const receivedThread = adminPage.locator('.messages-thread').filter({ hasText: subject })
    await expectWithRateLimitWait(receivedThread).toBeVisible()
    await receivedThread.click()
    await expectWithRateLimitWait(adminPage.getByText(initialMessage, { exact: true })).toBeVisible()
    await adminPage.getByPlaceholder('Escribe una respuesta…').fill(replyMessage)
    await adminPage.getByRole('button', { name: 'Enviar' }).click()
    await expectWithRateLimitWait(adminPage.getByText(replyMessage, { exact: true })).toBeVisible()

    await ownerPage.reload()
    await ownerPage.goto('/messages')
    const sentThread = ownerPage.locator('.messages-thread').filter({ hasText: subject })
    await expectWithRateLimitWait(sentThread).toBeVisible()
    await sentThread.click()
    await expectWithRateLimitWait(ownerPage.getByText(replyMessage, { exact: true })).toBeVisible()
  } finally {
    await ownerContext.close()
    await adminContext.close()
  }
})

test('mantiene los módulos principales dentro del viewport en escritorio, tablet y móvil', async ({ page }) => {
  test.setTimeout(300_000)
  await installAuthRateLimitRetry(page)
  await completeMfaSetupAndLogin(page, 'owner@edunation.test', true)

  const routes = [
    '/',
    '/students',
    '/teachers',
    '/academics',
    '/academics/sections',
    '/academics/schedules',
    '/enrollments',
    '/attendance',
    '/grades',
    '/messages',
    '/documents',
    '/institution',
    '/institution/members',
    '/institution/roles',
    '/finance',
    '/privacy',
    '/reports',
  ]
  const widths = [320, 375, 768, 1024, 1440]

  for (const width of widths) {
    await page.setViewportSize({ width, height: 900 })
    for (const route of routes) {
      await page.goto(route)
      await expectWithRateLimitWait(page.locator('.app-shell')).toBeVisible()
      await page.waitForLoadState('networkidle')
      if (route === '/enrollments') {
        const sampleEnrollment = page.getByRole('row').filter({ hasText: 'Mateo Estudiante' }).filter({ hasText: 'Matemáticas I' })
        await expectWithRateLimitWait(sampleEnrollment).toContainText('Período de prueba')
      }
      const dimensions = await page.evaluate(() => {
        const shell = document.querySelector('.app-shell')
        return {
          viewport: window.innerWidth,
          document: document.documentElement.scrollWidth,
          body: document.body.scrollWidth,
          shellClient: shell?.clientWidth ?? 0,
          shellScroll: shell?.scrollWidth ?? 0,
        }
      })
      expect(dimensions.document, `${route} desborda el documento a ${width}px: ${JSON.stringify(dimensions)}`).toBeLessThanOrEqual(width)
      expect(dimensions.body, `${route} desborda el body a ${width}px: ${JSON.stringify(dimensions)}`).toBeLessThanOrEqual(width)
      expect(dimensions.shellScroll, `${route} desborda el contenedor principal a ${width}px: ${JSON.stringify(dimensions)}`).toBeLessThanOrEqual(dimensions.shellClient + 1)
    }
  }
})
