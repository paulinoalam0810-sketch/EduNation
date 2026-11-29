import { expect, test } from '@playwright/test'

test('muestra el portal de inicio de sesión', async ({ page }) => {
  await page.goto('/login')

  await expect(page.getByRole('heading', { name: 'Bienvenido de nuevo' })).toBeVisible()
  await expect(page.getByLabel('Correo electrónico')).toBeVisible()
  await expect(page.getByLabel('Contraseña')).toBeVisible()
  await expect(page.getByRole('button', { name: /iniciar sesión/i })).toBeVisible()
})
