import { expect, test } from '@playwright/test'

import type { HealthResponse } from '../../src/types/health'
import { API_HEALTH_URL, CORS_HEADERS, stubSignedOut } from './fixtures/api'

test.describe('health page', () => {
  test('shows the status the API reports when the health check succeeds', async ({ page }) => {
    const body: HealthResponse = {
      status: 'Degraded',
      checks: [{ name: 'self', status: 'Degraded' }],
    }
    await stubSignedOut(page)
    await page.route(API_HEALTH_URL, (route) =>
      route.fulfill({ status: 200, headers: CORS_HEADERS, json: body }),
    )

    await page.goto('/')

    await expect(page.getByRole('main').getByRole('status')).toHaveText('Degraded', { exact: true })
  })

  test('shows an error alert when the API answers 503', async ({ page }) => {
    await stubSignedOut(page)
    // The app retries a failed query once before showing its error state; every request gets 503.
    await page.route(API_HEALTH_URL, (route) =>
      route.fulfill({ status: 503, headers: CORS_HEADERS, body: '' }),
    )

    await page.goto('/')

    await expect(page.getByRole('main').getByRole('alert')).toContainText('Could not reach the API')
  })
})
