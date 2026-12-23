<!-- source: sir-sdlc disciplines/test.md -->

---
name: test
description: Language-agnostic testing conventions - behavior over implementation, naming, isolation, determinism
---

# Test discipline

Rules are binding. Where one conflicts with a frozen contract, the contract wins.

## Behavior over implementation

- A test asserts what the unit does, not how it does it. A test that breaks on a rename that changed no behavior was testing the wrong thing.
- Assert on returned values and observable effects, never on private state.
- A mock stands in for a boundary the test cannot cross. Mocking the thing under test asserts only that the mock was configured.
- A test that would still pass with the implementation deleted is not a test.

## Naming

- A test name states the condition and the expected outcome, so a failure is legible without opening the file.
- A name that says "works" or "is correct" names nothing.
- The name must not claim more than the test checks. A name broader than its assertions misleads every later reader.

## Isolation

- Tests do not share mutable state, and they pass in any order.
- Each test creates what it needs and leaves nothing behind. A test depending on another's leftovers fails alone.
- No test depends on the wall clock, the ambient time zone, the network, or a fixed port.

## Determinism

- No sleeping. Wait on the condition, with a timeout, or make the operation synchronous for the test.
- Randomness is seeded, and the seed is reported on failure.
- A test that fails intermittently is treated as a failing test, not as noise to re-run.

## Coverage

- Every acceptance criterion has a test that would fail if the criterion were unmet.
- A test is shown able to fail — seen failing before it is made to pass, or shown to catch the defect it exists for when that defect is injected. Either establishes it; a test never observed failing has not been shown to test anything, and one whose failing input cannot occur tests nothing at all.
- The failure path is tested, not only the success path.
- A bug fix arrives with the test that reproduces it.

<!-- source: ../dm-conventions/testing/vitest-guidelines.md -->

# Vitest Guidelines

> Canonical conventions for unit and component testing (Vite + React + TypeScript).
> All new test files must follow these guidelines.

---

## Table of Contents

1. [Stack and Configuration](#1-stack-and-configuration)
2. [File and Folder Conventions](#2-file-and-folder-conventions)
3. [Test Structure](#3-test-structure)
4. [Rendering Components](#4-rendering-components)
5. [Querying the DOM](#5-querying-the-dom)
6. [User Interactions](#6-user-interactions)
7. [Mocking](#7-mocking)
8. [Async Testing](#8-async-testing)
9. [Parameterised Tests](#9-parameterised-tests)
10. [Snapshot Testing](#10-snapshot-testing)
11. [Coverage](#11-coverage)
12. [What to Test (and What Not To)](#12-what-to-test-and-what-not-to)

---

## 1. Stack and Configuration

| Package | Purpose |
|---|---|
| `vitest` | Test runner (native Vite integration, no Babel overhead) |
| `@vitest/coverage-v8` | Coverage via V8 (fast, no instrumentation) |
| `@testing-library/react` | Component rendering and DOM queries |
| `@testing-library/user-event` | Realistic user interaction simulation |
| `@testing-library/jest-dom` | Extended DOM matchers (`toBeVisible`, `toHaveValue`, etc.) |
| `jsdom` | Browser-like DOM environment |

**`vitest.config.ts`** — extend the existing `vite.config.ts` rather than duplicating it:

```ts
import { defineConfig, mergeConfig } from 'vitest/config'

import viteConfig from './vite.config'

export default mergeConfig(
  viteConfig,
  defineConfig({
    test: {
      environment: 'jsdom',
      globals: false,
      setupFiles: ['./src/test/setup.ts'],
      include: ['src/**/*.{test,spec}.{ts,tsx}'],
      coverage: {
        provider: 'v8',
        reporter: ['text', 'html', 'lcov'],
        include: ['src/**/*.{ts,tsx}'],
        exclude: ['src/main.tsx', 'src/test/**', 'src/types/**'],
      },
    },
  })
)
```

**`src/test/setup.ts`**:

```ts
import '@testing-library/jest-dom/vitest'
```

**`package.json` scripts**:

```json
{
  "scripts": {
    "test": "vitest run",
    "test:watch": "vitest",
    "test:coverage": "vitest run --coverage"
  }
}
```

---

## 2. File and Folder Conventions

- Place test files **alongside the source file** they test: `LoginPage.tsx` → `LoginPage.test.tsx`.
- Shared test utilities live in `src/test/` and are never imported by production code.
- Name test files `<Subject>.test.tsx` (components) or `<subject>.test.ts` (non-JSX).

```
src/
  pages/
    LoginPage.tsx
    LoginPage.test.tsx
  auth/
    useAuth.ts
    useAuth.test.ts
  test/
    setup.ts
    renderWithProviders.tsx   ← shared helper
    factories.ts              ← test data builders
```

---

## 3. Test Structure

Use `describe` to group by subject, and name each `it` block as a sentence that completes "it …":

```ts
describe('LoginPage', () => {
  it('renders email and password fields', () => { ... })
  it('shows a validation error when the form is submitted empty', async () => { ... })
  it('redirects to /dashboard after a successful login', async () => { ... })
})
```

**Avoid** grouping tests by lifecycle (`beforeEach` heavy setups are a smell — prefer explicit arrangement in each test).

---

## 4. Rendering Components

Always use the `renderWithProviders` helper so components get the full provider tree (TanStack Router, QueryClient, and the app's auth provider in projects that have one) without per-test boilerplate. It builds a fresh `QueryClient` (with `retry: false`) and a TanStack Router on `createMemoryHistory({ initialEntries })` for every test. The example below is from a project with an `AuthProvider`; a project without auth renders `ui` directly in the root route's `component`:

```tsx
// src/test/renderWithProviders.tsx
import {
  createMemoryHistory,
  createRootRouteWithContext,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import type { ReactNode } from 'react'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, type RenderOptions } from '@testing-library/react'

import { AuthProvider } from '../auth/AuthProvider'

interface Options extends RenderOptions {
  initialEntries?: string[]
}

export function renderWithProviders(ui: ReactNode, { initialEntries = ['/'], ...options }: Options = {}) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })

  // The root route renders the component under test; the index and splat
  // routes only make any initial path match.
  const rootRoute = createRootRouteWithContext<{ queryClient: QueryClient }>()({
    component: () => <AuthProvider>{ui}</AuthProvider>,
  })
  const routeTree = rootRoute.addChildren([
    createRoute({ getParentRoute: () => rootRoute, path: '/' }),
    createRoute({ getParentRoute: () => rootRoute, path: '$' }),
  ])

  const router = createRouter({
    routeTree,
    history: createMemoryHistory({ initialEntries }),
    context: { queryClient },
  })

  return render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
    options
  )
}
```

The router loads asynchronously, so the first query after `renderWithProviders` must be a `findBy*` query.

Source: https://tanstack.com/router/latest/docs/framework/react/how-to/setup-testing

Usage:

```tsx
import { screen } from '@testing-library/react'
import { expect, it } from 'vitest'

import { renderWithProviders } from '../test/renderWithProviders'
import { LoginPage } from './LoginPage'

it('renders the login form', async () => {
  renderWithProviders(<LoginPage />)
  expect(await screen.findByRole('button', { name: /sign in/i })).toBeInTheDocument()
})
```

---

## 5. Querying the DOM

**Priority order (highest to lowest):**

1. **Role** — `getByRole('button', { name: /submit/i })` — mirrors how assistive technology sees the page.
2. **Label text** — `getByLabelText(/email/i)` — for form fields.
3. **Placeholder / display text** — `getByPlaceholderText`, `getByText`.
4. **Test ID** — `getByTestId('consent-scope-list')` — last resort; use `data-testid` when no semantic query fits.

**Never** query by CSS class, tag name, or DOM structure — these break on any refactor.

```tsx
// Correct
const submitButton = screen.getByRole('button', { name: /sign in/i })

// Avoid
const submitButton = document.querySelector('.btn-primary')
```

---

## 6. User Interactions

Use `@testing-library/user-event` v14+ (not `fireEvent`) for realistic event sequences:

```tsx
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'

import { renderWithProviders } from '../test/renderWithProviders'
import { LoginPage } from './LoginPage'

it('shows a validation error when submitting an empty form', async () => {
  const user = userEvent.setup()
  renderWithProviders(<LoginPage />)

  await user.click(await screen.findByRole('button', { name: /sign in/i }))

  expect(screen.getByText(/email is required/i)).toBeVisible()
})
```

`userEvent.setup()` creates an instance that properly simulates focus, keyboard, and pointer events in sequence.

---

## 7. Mocking

### Module mocking with `vi.mock`

Mock at the module boundary, not inside components. Each resource module exports a named `<resource>Api` object (see [react-format.md § 7](../frontend/react-format.md#7-api-client-module-structure)); `vi.mock('../api/<resource>Api')` auto-mocks that object's functions:

```tsx
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'

import { authApi } from '../api/authApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { LoginPage } from './LoginPage'

vi.mock('../api/authApi')

it('calls authApi.login with the submitted credentials', async () => {
  const user = userEvent.setup()
  vi.mocked(authApi.login).mockResolvedValueOnce(undefined)

  renderWithProviders(<LoginPage />)
  await user.type(await screen.findByLabelText(/email/i), 'a@b.com')
  await user.type(screen.getByLabelText(/password/i), 'Secure1!')
  await user.click(screen.getByRole('button', { name: /sign in/i }))

  expect(authApi.login).toHaveBeenCalledWith({ email: 'a@b.com', password: 'Secure1!' })
})
```

### Testing the fetch wrapper and API modules

Component tests mock at the API-module boundary (above). The fetch wrapper (`src/api/client.ts`) and the API modules themselves are tested one level lower, against a stubbed `fetch`:

```ts
// src/api/client.test.ts
import { afterEach, expect, it, vi } from 'vitest'

import { ApiError, apiClient } from './client'

afterEach(() => {
  vi.unstubAllGlobals()
})

it('throws an ApiError with the ProblemDetails body on a non-2xx response', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
    ok: false,
    status: 404,
    headers: new Headers({ 'Content-Type': 'application/problem+json' }),
    json: async () => ({ title: 'Not Found', status: 404 }),
  }))

  const error = await apiClient.get('/api/clients/1').catch((err: unknown) => err)

  expect(error).toBeInstanceOf(ApiError)
  expect(error).toMatchObject({ status: 404, problem: { title: 'Not Found' } })
})
```

MSW (Mock Service Worker) is the network-mocking tool Vitest recommends, and is an acceptable alternative to `vi.stubGlobal` for these tests. It is optional, not mandated. The test environment stays `jsdom`.

Source: https://vitest.dev/guide/mocking/requests

### Mocking hooks

Prefer providing real context values through `renderWithProviders` over mocking `useAuth`. Only mock when testing the hook itself:

```ts
// Testing the hook in isolation
import { renderHook } from '@testing-library/react'
import { expect, it } from 'vitest'

import { AuthProvider } from './AuthProvider'
import { useAuth } from './useAuth'

it('starts as unauthenticated', () => {
  const { result } = renderHook(() => useAuth(), { wrapper: AuthProvider })
  expect(result.current.isAuthenticated).toBe(false)
})
```

### Spy functions

Use `vi.fn()` with descriptive names when passing handlers as props:

```ts
const handleApprove = vi.fn()
renderWithProviders(<ConsentPage onApprove={handleApprove} />)
```

---

## 8. Async Testing

Always `await` interactions and assertions on async state:

```ts
it('shows a server error when login fails', async () => {
  const user = userEvent.setup()
  vi.mocked(authApi.login).mockRejectedValueOnce(new ApiError(401, { detail: 'Invalid credentials' }))

  renderWithProviders(<LoginPage />)
  await user.click(await screen.findByRole('button', { name: /sign in/i }))

  expect(await screen.findByText(/invalid credentials/i)).toBeVisible()
})
```

Use `findBy*` queries (which return Promises) rather than `waitFor` + `getBy*` for elements that appear asynchronously — it is more concise and has the same retry behaviour.

For timers, use `vi.useFakeTimers()` / `vi.runAllTimers()` rather than real `setTimeout` delays.

---

## 9. Parameterised Tests

Use `it.each` (or `describe.each`) to reduce duplication across similar input scenarios:

```ts
it.each([
  ['', 'Email is required'],
  ['notanemail', 'Enter a valid email'],
])('shows "%s" validation error for email input "%s"', async (input, expectedError) => {
  const user = userEvent.setup()
  renderWithProviders(<RegisterPage />)

  const emailInput = await screen.findByLabelText(/email/i)
  if (input) await user.type(emailInput, input)
  await user.click(screen.getByRole('button', { name: /register/i }))

  expect(screen.getByText(expectedError)).toBeVisible()
})
```

---

## 10. Snapshot Testing

Snapshot tests are **not recommended** for page-level components — they are brittle and produce noisy diffs. Prefer explicit assertions on visible text and ARIA roles.

The only acceptable use of `toMatchSnapshot` is for pure data-transformation functions (e.g. serialising a type to a display string) where the output is stable and not tied to markup.

---

## 11. Coverage

Run coverage locally before pushing: `npm run test:coverage`.

**Targets (not enforced in CI yet, aim for these):**

| Metric | Target |
|---|---|
| Statements | ≥ 80% |
| Branches | ≥ 75% |
| Functions | ≥ 80% |

Coverage does **not** measure test quality — a test that renders a component and asserts nothing inflates coverage without value. Focus on meaningful assertions.

---

## 12. What to Test (and What Not To)

### Test

- User-visible behaviour: what text appears, what routes are navigated, what API calls are made.
- Error states: validation messages, server error banners, empty states.
- Access control: `ProtectedRoute` redirects when unauthenticated.
- Hook state transitions: initial → loading → success / error.

### Do not test

- Implementation details: internal state variable names, private methods, component re-render counts.
- Third-party library internals: TanStack Router's redirect logic, TanStack Query's retry behaviour.
- Styles or CSS classes — test visibility and layout semantics via ARIA, not class names.
- `main.tsx` bootstrap code.

<!-- source: ../dm-conventions/testing/playwright-guidelines.md -->

# Playwright Guidelines

> Canonical conventions for end-to-end testing with Playwright.
> All new e2e test files must follow these guidelines.

---

## Table of Contents

1. [Stack and Configuration](#1-stack-and-configuration)
2. [File and Folder Conventions](#2-file-and-folder-conventions)
3. [Test Isolation](#3-test-isolation)
4. [Locator Strategy](#4-locator-strategy)
5. [Assertions](#5-assertions)
6. [Authentication Fixture](#6-authentication-fixture)
7. [Page Object Models](#7-page-object-models)
8. [Mocking the Network](#8-mocking-the-network)
9. [Debugging](#9-debugging)
10. [CI Integration](#10-ci-integration)
11. [What to Test (and What Not To)](#11-what-to-test-and-what-not-to)

---

## 1. Stack and Configuration

**Package:** `@playwright/test` (dev dependency). Install the default browser with `npx playwright install chromium --with-deps`.

**`playwright.config.ts`**:

```ts
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  reporter: process.env.CI ? [['html'], ['github']] : [['html']],
  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:5173',
    trace: 'on-first-retry',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
  ],
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5173',
    reuseExistingServer: !process.env.CI,
  },
});
```

**`package.json` scripts**:

```json
{
  "scripts": {
    "e2e": "playwright test",
    "e2e:ui": "playwright test --ui",
    "e2e:debug": "playwright test --debug"
  }
}
```

---

## 2. File and Folder Conventions

```
tests/
  e2e/
    fixtures/
      auth.ts          ← authenticated page fixture
    pages/             ← Page Object Models
      LoginPage.ts
      ConsentPage.ts
    auth.spec.ts
    clients.spec.ts
    consent.spec.ts
    profile.spec.ts
```

- One spec file per feature area — keep files focused.
- Page Object Models go in `tests/e2e/pages/`.
- Fixtures go in `tests/e2e/fixtures/`.
- No production source code in `tests/e2e/` — the folder is test-only.

---

## 3. Test Isolation

Each test must be fully independent. Never share state between tests via module-level variables or test ordering.

**Each test gets its own user** — create a fresh account (or use the `authenticatedPage` fixture which does this automatically) so tests never collide on shared database rows:

```ts
// Correct — unique email per test prevents conflicts
const email = `user-${Date.now()}@test.local`;
```

**Storage state per suite** — authenticate once per spec file using `storageState`, not on every test:

```ts
// auth.setup.ts
import { test as setup } from '@playwright/test';

setup('authenticate', async ({ page }) => {
  await page.goto('/register');
  // ... register and log in
  await page.context().storageState({ path: 'tests/e2e/.auth/user.json' });
});
```

Then reference it in `playwright.config.ts` for the authenticated project:

```ts
{
  name: 'authenticated',
  use: { storageState: 'tests/e2e/.auth/user.json' },
  dependencies: ['setup'],
}
```

---

## 4. Locator Strategy

**Priority order (highest to lowest):**

1. **Role** — `page.getByRole('button', { name: /sign in/i })` — most resilient to markup changes.
2. **Label** — `page.getByLabel('Email address')` — for form fields.
3. **Text** — `page.getByText('Dashboard')` — for headings and static content.
4. **Test ID** — `page.getByTestId('scope-list')` — last resort; add `data-testid` when no semantic locator fits.

**Never** use CSS selectors (`.btn-primary`) or XPath — they break on any styling or structural change.

### Chaining and filtering

Narrow to the right element when multiple similar elements exist:

```ts
// Click "Delete" only for the client named "My App"
await page
  .getByRole('listitem')
  .filter({ hasText: 'My App' })
  .getByRole('button', { name: /delete/i })
  .click();
```

### Generating locators

Use `npx playwright codegen http://localhost:5173` to auto-generate role/label-based locators. Always review and simplify the generated output — codegen is a starting point, not a final answer.

---

## 5. Assertions

Always use **web-first assertions** — they automatically retry until the condition is met or the timeout expires:

```ts
// Correct — retries until visible
await expect(page.getByText('Dashboard')).toBeVisible();

// Avoid — does not retry; will fail on slow renders
expect(await page.getByText('Dashboard').isVisible()).toBe(true);
```

Use `expect.soft()` when you want to collect multiple failures in one test run without stopping early:

```ts
await expect.soft(page.getByTestId('client-name')).toHaveText('My App');
await expect.soft(page.getByTestId('client-id')).not.toBeEmpty();
```

**Common assertions:**

```ts
await expect(page).toHaveURL('/dashboard');
await expect(page.getByRole('heading')).toHaveText('Welcome');
await expect(page.getByRole('button', { name: /delete/i })).toBeDisabled();
await expect(page.getByRole('alert')).toContainText('Invalid credentials');
```

---

## 6. Authentication Fixture

Extend Playwright's base `test` with an `authenticatedPage` fixture so tests that need a logged-in user get one without repeating login steps:

```ts
// tests/e2e/fixtures/auth.ts
import { test as base, expect } from '@playwright/test';

type AuthFixtures = {
  authenticatedPage: Page;
};

export const test = base.extend<AuthFixtures>({
  authenticatedPage: async ({ page }, use) => {
    const email = `user-${Date.now()}@test.local`;
    const password = 'Secure1!';

    await page.goto('/register');
    await page.getByLabel(/email/i).fill(email);
    await page.getByLabel(/username/i).fill(`user${Date.now()}`);
    await page.getByLabel(/^password$/i).fill(password);
    await page.getByRole('button', { name: /register/i }).click();

    await expect(page).toHaveURL('/dashboard');
    await use(page);
  },
});

export { expect } from '@playwright/test';
```

Usage in specs:

```ts
import { test, expect } from '../fixtures/auth';

test('creates a new client', async ({ authenticatedPage: page }) => {
  await page.goto('/clients/new');
  // ...
});
```

---

## 7. Page Object Models

Use Page Object Models (POMs) for pages that appear in multiple spec files. A POM encapsulates locators and actions so they are defined once and reused:

```ts
// tests/e2e/pages/LoginPage.ts
import type { Page } from '@playwright/test';

export class LoginPage {
  constructor(private readonly page: Page) {}

  async goto() {
    await this.page.goto('/login');
  }

  async login(email: string, password: string) {
    await this.page.getByLabel(/email/i).fill(email);
    await this.page.getByLabel(/password/i).fill(password);
    await this.page.getByRole('button', { name: /sign in/i }).click();
  }

  get errorMessage() {
    return this.page.getByRole('alert');
  }
}
```

Usage:

```ts
import { LoginPage } from '../pages/LoginPage';

test('shows an error on wrong password', async ({ page }) => {
  const loginPage = new LoginPage(page);
  await loginPage.goto();
  await loginPage.login('a@b.com', 'wrongpassword');
  await expect(loginPage.errorMessage).toContainText('Invalid credentials');
});
```

**Guidance:** only create a POM when a page's interactions are shared across multiple spec files. A page used in one spec does not need a POM.

---

## 8. Mocking the Network

Avoid calling the real backend from e2e tests when possible for third-party or non-owned services. For backends we own and control, prefer hitting the real dev server. Mock the network only when:

- Testing error states that are hard to reproduce (500, network timeout).
- The dependency is a third-party service outside our control.

```ts
// Mock a 500 on the clients endpoint
await page.route('**/api/clients', route =>
  route.fulfill({ status: 500, body: JSON.stringify({ error: 'Internal Server Error' }) })
);
```

---

## 9. Debugging

**Local debugging:**

```bash
# Step through a test interactively
npm run e2e:debug

# Run a single test file
npx playwright test auth.spec.ts

# Run a single test by line number
npx playwright test auth.spec.ts:12
```

**UI mode** (`npm run e2e:ui`) provides a visual test runner with time-travel through each test step — use this for authoring and diagnosing failures locally.

**Traces** are captured on the first retry (`trace: 'on-first-retry'` in config). After a CI failure, download the HTML report and open the trace viewer:

```bash
npx playwright show-report
```

The trace viewer shows a full timeline of network requests, DOM snapshots, and console output — use it instead of adding `console.log` statements.

**Screenshots and videos** are generally not needed when traces are enabled. Avoid enabling them by default as they slow down the test run.

---

## 10. CI Integration

Tests run on Linux in CI (cost-effective, consistent). The GitHub Actions workflow should:

1. Install only the needed browser: `npx playwright install chromium --with-deps`.
2. Run tests in parallel (default).
3. Upload the Playwright HTML report as a build artifact on failure.

```yaml
- name: Install Playwright browsers
  run: npx playwright install chromium --with-deps

- name: Run e2e tests
  run: npm run e2e

- name: Upload Playwright report
  if: failure()
  uses: actions/upload-artifact@v4
  with:
    name: playwright-report
    path: playwright-report/
```

**Do not commit `.auth/` files** — add `tests/e2e/.auth/` to `.gitignore`.

---

## 11. What to Test (and What Not To)

### Test

- Full user journeys across multiple pages (register → dashboard, create client → see in list).
- Auth boundaries: unauthenticated access is blocked; authenticated access succeeds.
- OAuth consent flow end-to-end.
- Error recovery: wrong password shows error; user can retry.
- Form validation feedback in the browser (not just in unit tests).

### Do not test

- Third-party services (external OAuth providers, payment gateways) — mock them.
- Implementation details: API request payloads belong in Vitest unit tests.
- Every permutation of form validation — cover the happy path and one error path in e2e; exhaustive validation belongs in Vitest.
- Static content that doesn't change (exact copyright text, footer links).
