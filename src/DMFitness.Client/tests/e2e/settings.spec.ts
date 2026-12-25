import { expect, type Page, type Route, test } from '@playwright/test'

import type { CurrentUser } from '../../src/types/auth'
import { WEIGHT_UNITS, type UserSettings, type UserSettingsInput } from '../../src/types/settings'
import { API_ORIGIN, CORS_HEADERS, fulfillPreflight, stubHealth, stubSignedIn } from './fixtures/api'

const user: CurrentUser = { sub: 'user-123', name: 'Dana Marsh', email: 'dana.marsh@example.com' }

// WCAG 2.2 SC 2.5.8 minimum target size, in CSS px.
const MIN_TARGET = 24

// The narrow viewport width the layout check uses, in CSS px.
const NARROW_WIDTH = 360

const SETTINGS_URL = `${API_ORIGIN}/api/settings`

const KILOGRAMS = 'Kilograms (kg)'
const POUNDS = 'Pounds (lb)'

// A PUT /api/settings the stub received.
interface SettingsWrite {
  body: unknown
  requestedWith: string | null
}

function isWeightUnitInput(body: unknown): body is UserSettingsInput {
  if (typeof body !== 'object' || body === null || !('weightUnit' in body)) return false
  return (WEIGHT_UNITS as readonly unknown[]).includes(body.weightUnit)
}

function validationProblem(route: Route) {
  return route.fulfill({
    status: 400,
    headers: { ...CORS_HEADERS, 'Content-Type': 'application/problem+json' },
    body: JSON.stringify({
      title: 'One or more validation errors occurred.',
      status: 400,
      errors: { weightUnit: ['weightUnit must be kg or lb.'] },
    }),
  })
}

// Imitates the settings API over a store of one saved unit, which starts at `initial`: GET answers
// the unit saved last, a PUT with a valid unit saves and answers it, and every PUT is recorded.
async function stubSettingsApi(page: Page, initial: UserSettings) {
  let saved: UserSettings = initial
  const writes: SettingsWrite[] = []

  await page.route(SETTINGS_URL, async (route) => {
    const request = route.request()
    const method = request.method()
    if (method === 'OPTIONS') return fulfillPreflight(route)
    if (method === 'GET') return route.fulfill({ status: 200, headers: CORS_HEADERS, json: saved })
    if (method !== 'PUT') return route.fulfill({ status: 405, headers: CORS_HEADERS, body: '' })

    const body: unknown = request.postDataJSON()
    writes.push({ body, requestedWith: await request.headerValue('X-Requested-With') })
    if (!isWeightUnitInput(body)) return validationProblem(route)
    saved = { weightUnit: body.weightUnit }
    return route.fulfill({ status: 200, headers: CORS_HEADERS, json: saved })
  })

  return writes
}

async function signedIn(page: Page, initial: UserSettings) {
  await stubSignedIn(page, user)
  await stubHealth(page)
  return stubSettingsApi(page, initial)
}

function weightUnitGroup(page: Page) {
  return page.getByRole('main').getByRole('group', { name: 'Weight unit', exact: true })
}

function radio(page: Page, name: typeof KILOGRAMS | typeof POUNDS) {
  return weightUnitGroup(page).getByRole('radio', { name, exact: true })
}

function savedStatus(page: Page) {
  return page.getByRole('main').getByRole('status')
}

test.describe('weight unit', () => {
  test('a user whose saved unit is kg sees Kilograms checked, choosing Pounds puts lb once, and lb stays checked after a reload', async ({
    page,
  }) => {
    const writes = await signedIn(page, { weightUnit: 'kg' })
    await page.goto('/account')

    await expect(radio(page, KILOGRAMS)).toBeChecked()
    await expect(radio(page, POUNDS)).not.toBeChecked()

    // click, not check: check() fails when the radio is not checked the instant its click returns,
    // and the controlled radio shows the choice only once the save's pending state renders.
    await radio(page, POUNDS).click()

    await expect(radio(page, POUNDS)).toBeChecked()
    await expect(savedStatus(page)).toHaveText('Weight unit saved.', { exact: true })
    expect(writes).toEqual([{ body: { weightUnit: 'lb' }, requestedWith: 'XMLHttpRequest' }])

    await page.reload()

    await expect(radio(page, POUNDS)).toBeChecked()
    await expect(radio(page, KILOGRAMS)).not.toBeChecked()
    expect(writes).toHaveLength(1)
  })

  test('ArrowDown on the checked Kilograms radio puts lb once and checks Pounds', async ({ page }) => {
    const writes = await signedIn(page, { weightUnit: 'kg' })
    await page.goto('/account')
    await expect(radio(page, KILOGRAMS)).toBeChecked()

    await radio(page, KILOGRAMS).focus()
    await page.keyboard.press('ArrowDown')

    await expect(radio(page, POUNDS)).toBeChecked()
    await expect(savedStatus(page)).toHaveText('Weight unit saved.', { exact: true })
    expect(writes).toEqual([{ body: { weightUnit: 'lb' }, requestedWith: 'XMLHttpRequest' }])
  })

  test('each weight unit radio is at least 24 by 24 CSS px', async ({ page }) => {
    await signedIn(page, { weightUnit: 'kg' })
    await page.goto('/account')

    for (const name of [KILOGRAMS, POUNDS] as const) {
      const control = radio(page, name)
      await expect(control).toBeVisible()
      await expect
        .poll(async () => (await control.boundingBox())?.width ?? 0, { message: `${name} is at least 24 px wide` })
        .toBeGreaterThanOrEqual(MIN_TARGET)
      await expect
        .poll(async () => (await control.boundingBox())?.height ?? 0, { message: `${name} is at least 24 px tall` })
        .toBeGreaterThanOrEqual(MIN_TARGET)
    }
  })

  test.describe('360 px layout', () => {
    test.use({ viewport: { width: NARROW_WIDTH, height: 800 } })

    test('the Account page with the settings loaded has no horizontal scroll', async ({ page }) => {
      await signedIn(page, { weightUnit: 'kg' })
      await page.goto('/account')
      await expect(radio(page, KILOGRAMS)).toBeChecked()

      await expect
        .poll(() => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth))
        .toBeLessThanOrEqual(0)
    })
  })

  test('the Account link in the Main navigation opens /account with the Weight unit group', async ({ page }) => {
    await signedIn(page, { weightUnit: 'kg' })
    await page.goto('/')

    await page
      .getByRole('banner')
      .getByRole('navigation', { name: 'Main', exact: true })
      .getByRole('link', { name: 'Account', exact: true })
      .click()

    await expect(page).toHaveURL((url) => url.pathname === '/account')
    await expect(weightUnitGroup(page)).toBeVisible()
  })
})
