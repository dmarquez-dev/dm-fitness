import { expect, test } from '@playwright/test'

import type { HealthResponse } from '../../src/types/health'

// The page runs on http://localhost:5173 and calls the API on http://localhost:5080, so a stubbed
// response must carry the CORS header the real API sends or the browser discards it.
const API_HEALTH_URL = 'http://localhost:5080/health'
const CORS_HEADERS = { 'Access-Control-Allow-Origin': 'http://localhost:5173' }

test.describe('health page', () => {
  test('shows the status the API reports when the health check succeeds', async ({ page }) => {
    const body: HealthResponse = {
      status: 'Degraded',
      checks: [{ name: 'self', status: 'Degraded' }],
    }
    await page.route(API_HEALTH_URL, (route) =>
      route.fulfill({ status: 200, headers: CORS_HEADERS, json: body }),
    )

    await page.goto('/')

    await expect(page.getByRole('main').getByRole('status')).toHaveText('Degraded', { exact: true })
  })

  test('shows an error alert when the API answers 503', async ({ page }) => {
    // The app retries a failed query once before showing its error state; every request gets 503.
    await page.route(API_HEALTH_URL, (route) =>
      route.fulfill({ status: 503, headers: CORS_HEADERS, body: '' }),
    )

    await page.goto('/')

    await expect(page.getByRole('main').getByRole('alert')).toContainText('Could not reach the API')
  })
})
