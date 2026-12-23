import type { Page, Route } from '@playwright/test'

import type { CurrentUser } from '../../../src/types/auth'
import type { HealthResponse } from '../../../src/types/health'

// The page runs on http://localhost:5173 and calls the API on http://localhost:5080 with
// credentials: 'include', so a stubbed response must carry the CORS headers the real API sends,
// Allow-Credentials included, or the browser discards it.
export const APP_ORIGIN = 'http://localhost:5173'
export const API_ORIGIN = 'http://localhost:5080'
export const API_HEALTH_URL = `${API_ORIGIN}/health`
export const API_ME_URL = `${API_ORIGIN}/api/auth/me`
export const API_LOGOUT_URL = `${API_ORIGIN}/api/auth/logout`
export const API_LOGIN_PATH = '/api/auth/login'

export const CORS_HEADERS = {
  'Access-Control-Allow-Origin': APP_ORIGIN,
  'Access-Control-Allow-Credentials': 'true',
}

// Answers a CORS preflight the way the API does, for requests that send X-Requested-With: the
// methods and headers are the ones the API's CORS policy allows.
export function fulfillPreflight(route: Route) {
  return route.fulfill({
    status: 204,
    headers: {
      ...CORS_HEADERS,
      'Access-Control-Allow-Methods': 'GET, POST, PUT, PATCH, DELETE',
      'Access-Control-Allow-Headers': 'X-Requested-With, Content-Type',
    },
  })
}

export function stubSignedOut(page: Page) {
  return page.route(API_ME_URL, (route) => route.fulfill({ status: 401, headers: CORS_HEADERS, body: '' }))
}

export function stubSignedIn(page: Page, user: CurrentUser) {
  return page.route(API_ME_URL, (route) => route.fulfill({ status: 200, headers: CORS_HEADERS, json: user }))
}

export function stubHealth(page: Page, body: HealthResponse = { status: 'Healthy', checks: [] }) {
  return page.route(API_HEALTH_URL, (route) => route.fulfill({ status: 200, headers: CORS_HEADERS, json: body }))
}

export function stubLogout(page: Page) {
  return page.route(API_LOGOUT_URL, (route) =>
    route.request().method() === 'OPTIONS'
      ? fulfillPreflight(route)
      : route.fulfill({ status: 204, headers: CORS_HEADERS }),
  )
}

// Sign-in is a full browser navigation to the API. Every navigation to the API origin is answered
// here, so a wrong login path still stays inside the browser and fails the test's own assertion.
export function stubApiNavigations(page: Page) {
  return page.route(`${API_ORIGIN}/**`, (route) =>
    route.request().isNavigationRequest()
      ? route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><title>Sign-in stub</title>' })
      : route.fallback(),
  )
}

// Resolves with the first navigation the page starts to the API origin.
export function waitForApiNavigation(page: Page) {
  return page.waitForRequest(
    (request) => request.isNavigationRequest() && new URL(request.url()).origin === API_ORIGIN,
  )
}
