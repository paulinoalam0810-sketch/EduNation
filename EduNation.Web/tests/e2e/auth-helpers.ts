import type { Locator, Page } from '@playwright/test'

const RATE_LIMIT_WAIT_MS = 65_000

/**
 * Submit an authentication step and retry once when the API's per-IP
 * fixed-window limiter returns 429. This keeps the real limiter enabled.
 */
export async function clickLoginWithRateLimitRetry(page: Page, button: Locator) {
  for (let attempt = 0; attempt < 2; attempt += 1) {
    const responsePromise = page.waitForResponse(
      response => response.url().includes('/api/auth/login'),
      { timeout: 15_000 },
    )

    await button.click()
    const response = await responsePromise

    if (response.status() !== 429) return

    if (attempt === 1) {
      throw new Error('Authentication remained rate-limited after one 65-second retry.')
    }

    await page.waitForTimeout(RATE_LIMIT_WAIT_MS)
  }
}

/**
 * Transparently retries a rejected authentication HTTP request once after
 * the fixed-window rate limit resets. No API security settings are changed.
 */
export async function installAuthRateLimitRetry(page: Page) {
  await page.route('**/api/auth/**', async route => {
    let response = await route.fetch()
    if (response.status() === 429) {
      await page.waitForTimeout(RATE_LIMIT_WAIT_MS)
      response = await route.fetch()
    }
    await route.fulfill({ response })
  })
}
