import { expect, type Locator, type Page, test } from '@playwright/test'

import type { CurrentUser } from '../../src/types/auth'
import {
  API_LOGIN_PATH,
  API_LOGOUT_URL,
  APP_ORIGIN,
  stubApiNavigations,
  stubHealth,
  stubLogout,
  stubSignedIn,
  stubSignedOut,
  waitForApiNavigation,
} from './fixtures/api'

const user: CurrentUser = { sub: 'user-123', name: 'Dana Marsh', email: 'dana.marsh@example.com' }

// WCAG 2.2 SC 2.5.8 minimum target size, in CSS px.
const MIN_TARGET = 24

function signInButton(page: Page) {
  return page.getByRole('banner').getByRole('button', { name: 'Sign in', exact: true })
}

function signOutButton(page: Page) {
  return page.getByRole('banner').getByRole('button', { name: 'Sign out', exact: true })
}

async function expectTargetSize(button: Locator) {
  await expect(button).toBeVisible()
  await expect.poll(async () => (await button.boundingBox())?.width ?? 0).toBeGreaterThanOrEqual(MIN_TARGET)
  await expect.poll(async () => (await button.boundingBox())?.height ?? 0).toBeGreaterThanOrEqual(MIN_TARGET)
}

async function expectNoHorizontalScroll(page: Page) {
  await expect
    .poll(() =>
      page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth),
    )
    .toBeLessThanOrEqual(0)
}

test.describe('sign in', () => {
  test('sends a signed-out user to the API login with the current page as returnUrl', async ({ page }) => {
    await stubApiNavigations(page)
    await stubSignedOut(page)
    await stubHealth(page)
    await page.goto('/')

    const navigation = waitForApiNavigation(page)
    await signInButton(page).click()

    const loginUrl = new URL((await navigation).url())
    expect(loginUrl.pathname).toBe(API_LOGIN_PATH)
    expect(loginUrl.searchParams.get('returnUrl')).toBe(`${APP_ORIGIN}/`)
  })

  test('starts sign-in from the keyboard with a visible focus indicator on the Sign in button', async ({
    page,
  }) => {
    await stubApiNavigations(page)
    await stubSignedOut(page)
    await stubHealth(page)
    await page.goto('/')
    const button = signInButton(page)
    await expect(button).toBeVisible()

    for (let presses = 0; presses < 10; presses++) {
      await page.keyboard.press('Tab')
      if (await button.evaluate((element) => element === document.activeElement)) break
    }

    await expect(button).toBeFocused()
    await expect
      .poll(() =>
        button.evaluate((element) => {
          const style = getComputedStyle(element)
          return style.outlineStyle !== 'none' || style.boxShadow !== 'none'
        }),
      )
      .toBe(true)

    const navigation = waitForApiNavigation(page)
    await page.keyboard.press('Enter')

    expect(new URL((await navigation).url()).pathname).toBe(API_LOGIN_PATH)
  })
})

test.describe('sign out', () => {
  test('shows the signed-in user, signs out with X-Requested-With and then offers Sign in', async ({ page }) => {
    await stubSignedIn(page, user)
    await stubLogout(page)
    await stubHealth(page)
    await page.goto('/')

    const banner = page.getByRole('banner')
    await expect(banner).toContainText(user.name ?? '')

    const logout = page.waitForRequest(
      (request) => request.url() === API_LOGOUT_URL && request.method() === 'POST',
    )
    await signOutButton(page).click()

    expect((await (await logout).allHeaders())['x-requested-with']).toBe('XMLHttpRequest')
    await expect(signInButton(page)).toBeVisible()
    await expect(banner).not.toContainText(user.name ?? '')
  })
})

test.describe('account page', () => {
  test('sends a signed-out visitor to the API login with /account as returnUrl', async ({ page }) => {
    await stubApiNavigations(page)
    await stubSignedOut(page)

    const navigation = waitForApiNavigation(page)
    await page.goto('/account')

    const loginUrl = new URL((await navigation).url())
    expect(loginUrl.pathname).toBe(API_LOGIN_PATH)
    expect(new URL(loginUrl.searchParams.get('returnUrl') ?? '', APP_ORIGIN).pathname).toBe('/account')
  })

  test('shows the signed-in user name and email under the Account heading', async ({ page }) => {
    await stubSignedIn(page, user)
    await page.goto('/account')

    const main = page.getByRole('main')
    await expect(main.getByRole('heading', { level: 1, name: 'Account', exact: true })).toBeVisible()
    await expect(main.getByText(user.name ?? '', { exact: true })).toBeVisible()
    await expect(main.getByText(user.email ?? '', { exact: true })).toBeVisible()
  })
})

test.describe('header target size', () => {
  test('renders the Sign in button at least 24 by 24 CSS px', async ({ page }) => {
    await stubSignedOut(page)
    await stubHealth(page)
    await page.goto('/')

    await expectTargetSize(signInButton(page))
  })

  test('renders the Sign out button at least 24 by 24 CSS px', async ({ page }) => {
    await stubSignedIn(page, user)
    await stubHealth(page)
    await page.goto('/')

    await expectTargetSize(signOutButton(page))
  })
})

test.describe('320 px viewport', () => {
  test.use({ viewport: { width: 320, height: 640 } })

  test('has no horizontal scroll on / when signed out', async ({ page }) => {
    await stubSignedOut(page)
    await stubHealth(page)
    await page.goto('/')
    await expect(signInButton(page)).toBeVisible()
    await expect(page.getByRole('main').getByRole('status')).toHaveText('Healthy', { exact: true })

    await expectNoHorizontalScroll(page)
  })

  test('has no horizontal scroll on / when signed in with a long name', async ({ page }) => {
    const longName = 'Maximiliana Wolfeschlegelsteinhausenbergerdorff'
    expect(longName.length).toBeGreaterThanOrEqual(30)
    await stubSignedIn(page, { ...user, name: longName })
    await stubHealth(page)
    await page.goto('/')
    await expect(page.getByRole('banner')).toContainText(longName)
    await expect(signOutButton(page)).toBeVisible()
    await expect(page.getByRole('main').getByRole('status')).toHaveText('Healthy', { exact: true })

    await expectNoHorizontalScroll(page)
  })
})
