import { expect, type Locator, type Page, type Request, type Route, test } from '@playwright/test'

import type { CurrentUser } from '../../src/types/auth'
import {
  EXERCISE_MUSCLES,
  type Exercise,
  type ExerciseInput,
  type ExercisePage,
  type ExerciseSummary,
} from '../../src/types/exercise'
import { API_ORIGIN, CORS_HEADERS, fulfillPreflight, stubHealth, stubSignedIn } from './fixtures/api'

const user: CurrentUser = { sub: 'user-123', name: 'Dana Marsh', email: 'dana.marsh@example.com' }

// WCAG 2.2 SC 2.5.8 minimum target size, in CSS px.
const MIN_TARGET = 24

// The narrow viewport width the layout checks use, in CSS px.
const NARROW_WIDTH = 360

// The longest exercise name in the seed (58 characters).
const LONGEST_NAME = 'Lying Close-Grip Barbell Triceps Extension Behind The Head'

// A custom exercise name at the 100-character limit.
const LONG_CUSTOM_NAME =
  'Half-Kneeling Single-Arm Cable Row With Pause And Slow Lowering For Upper Back Thickness And Posture'

// One instruction at the 1000-character limit.
const LONG_STEP =
  'Keep your shoulder blades pulled back and down, brace your core, and move only at the working joint while breathing out on the effort. '
    .repeat(10)
    .slice(0, 1000)

const CATALOG_EXERCISE: Exercise = {
  id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d05',
  name: LONGEST_NAME,
  force: 'push',
  level: 'intermediate',
  mechanic: 'isolation',
  equipment: 'barbell',
  primaryMuscles: ['triceps'],
  secondaryMuscles: [],
  instructions: ['Lie on a flat bench holding the bar behind your head.', 'Extend your arms over your chest.'],
  category: 'strength',
  isCustom: false,
}

const CUSTOM_EXERCISE: Exercise = {
  id: '7d1e2f30-5b6c-4d8e-9a0b-c1d2e3f4a501',
  name: 'Banded Pull-Apart',
  force: 'pull',
  level: 'beginner',
  mechanic: 'isolation',
  equipment: 'bands',
  primaryMuscles: ['shoulders'],
  secondaryMuscles: ['middle back', 'traps'],
  instructions: ['Hold a band in front of you at shoulder height.', 'Pull it apart until it touches your chest.'],
  category: 'strength',
  isCustom: true,
}

const LONG_CUSTOM_EXERCISE: Exercise = {
  ...CUSTOM_EXERCISE,
  id: '7d1e2f30-5b6c-4d8e-9a0b-c1d2e3f4a502',
  name: LONG_CUSTOM_NAME,
  instructions: [LONG_STEP, 'Return to the start under control.'],
}

// The id the stub gives the exercise it creates.
const CREATED_ID = '7d1e2f30-5b6c-4d8e-9a0b-c1d2e3f4a5ff'

// Every control of the form filled, and the request body that filling must produce.
const NEW_EXERCISE = {
  typedInstructions: '  Attach an ankle cuff to a low pulley and stand side-on to the stack.  \n\n  Raise the outside leg out to the side, then lower it slowly.\n',
  input: {
    name: 'Cable Hip Abduction',
    force: 'pull',
    level: 'intermediate',
    mechanic: 'isolation',
    equipment: 'cable',
    primaryMuscles: ['abductors', 'glutes'],
    secondaryMuscles: ['hamstrings'],
    instructions: [
      'Attach an ankle cuff to a low pulley and stand side-on to the stack.',
      'Raise the outside leg out to the side, then lower it slowly.',
    ],
    category: 'strength',
  } satisfies ExerciseInput,
}

const EXERCISES_PATH = '/api/exercises'

// A non-GET request the stub received.
interface Write {
  method: string
  path: string
  body: unknown
  requestedWith: string | null
}

interface StubOptions {
  exercises: Exercise[]
  // When set, POST /api/exercises answers this status as a problem instead of creating.
  createStatus?: 409
}

function isExercisesUrl(url: URL) {
  return url.origin === API_ORIGIN && (url.pathname === EXERCISES_PATH || url.pathname.startsWith(`${EXERCISES_PATH}/`))
}

function summaryOf({ id, name, level, category, equipment, primaryMuscles, isCustom }: Exercise): ExerciseSummary {
  return { id, name, level, category, equipment, primaryMuscles, isCustom }
}

function inputOf({ name, force, level, mechanic, equipment, primaryMuscles, secondaryMuscles, instructions, category }: Exercise): ExerciseInput {
  return { name, force, level, mechanic, equipment, primaryMuscles, secondaryMuscles, instructions, category }
}

function byName(a: Exercise, b: Exercise) {
  const left = a.name.toLowerCase()
  const right = b.name.toLowerCase()
  return left < right ? -1 : left > right ? 1 : 0
}

function problem(route: Route, status: number, title: string, detail?: string) {
  return route.fulfill({
    status,
    headers: { ...CORS_HEADERS, 'Content-Type': 'application/problem+json' },
    body: JSON.stringify({ title, status, detail }),
  })
}

// GET /api/exercises: source narrows to catalog or the caller's own exercises, any other source is a
// 400, and the items are ordered by name and paged.
function listPage(exercises: Exercise[], query: URLSearchParams): ExercisePage | null {
  const source = query.get('source')
  if (source !== null && source !== 'catalog' && source !== 'mine') return null
  const page = Number(query.get('page') ?? '1')
  const pageSize = Number(query.get('pageSize') ?? '20')
  const matching = exercises
    .filter((exercise) => source === null || exercise.isCustom === (source === 'mine'))
    .sort(byName)
  return {
    items: matching.slice((page - 1) * pageSize, page * pageSize).map(summaryOf),
    page,
    pageSize,
    totalCount: matching.length,
  }
}

// Imitates the exercises API over an in-memory store, answering preflights and recording every
// non-GET request it receives.
async function stubExerciseApi(page: Page, { exercises, createStatus }: StubOptions) {
  const store = new Map(exercises.map((exercise) => [exercise.id, exercise]))
  const writes: Write[] = []

  await page.route(isExercisesUrl, async (route) => {
    const request = route.request()
    const method = request.method()
    if (method === 'OPTIONS') return fulfillPreflight(route)

    const url = new URL(request.url())
    const id = url.pathname === EXERCISES_PATH ? null : decodeURIComponent(url.pathname.slice(EXERCISES_PATH.length + 1))
    if (method !== 'GET') {
      writes.push({
        method,
        path: url.pathname,
        body: request.postDataJSON(),
        requestedWith: await request.headerValue('X-Requested-With'),
      })
    }

    if (id === null && method === 'GET') {
      const body = listPage([...store.values()], url.searchParams)
      return body === null
        ? problem(route, 400, 'One or more validation errors occurred.')
        : route.fulfill({ status: 200, headers: CORS_HEADERS, json: body })
    }
    if (id === null && method === 'POST') {
      if (createStatus === 409) {
        return problem(route, 409, 'Conflict', 'You already have a custom exercise with this name.')
      }
      const input = request.postDataJSON() as ExerciseInput
      const created: Exercise = { ...input, id: CREATED_ID, name: input.name.trim(), isCustom: true }
      store.set(created.id, created)
      return route.fulfill({
        status: 201,
        headers: { ...CORS_HEADERS, Location: `${EXERCISES_PATH}/${created.id}` },
        json: created,
      })
    }

    const existing = id === null ? undefined : store.get(id)
    if (existing === undefined) return problem(route, 404, 'Not Found')
    if (method === 'GET') return route.fulfill({ status: 200, headers: CORS_HEADERS, json: existing })
    if (!existing.isCustom) return problem(route, 404, 'Not Found')
    if (method === 'PUT') {
      const input = request.postDataJSON() as ExerciseInput
      const updated: Exercise = { ...input, id: existing.id, name: input.name.trim(), isCustom: true }
      store.set(updated.id, updated)
      return route.fulfill({ status: 200, headers: CORS_HEADERS, json: updated })
    }
    if (method === 'DELETE') {
      store.delete(existing.id)
      return route.fulfill({ status: 204, headers: CORS_HEADERS })
    }
    return problem(route, 405, 'Method Not Allowed')
  })

  return writes
}

async function signedIn(page: Page, options: StubOptions) {
  await stubSignedIn(page, user)
  await stubHealth(page)
  return stubExerciseApi(page, options)
}

// Resolves with the next list request whose query string satisfies the predicate.
function waitForListRequest(page: Page, matches: (query: URLSearchParams) => boolean) {
  return page.waitForRequest((request: Request) => {
    const url = new URL(request.url())
    return url.origin === API_ORIGIN && url.pathname === EXERCISES_PATH && request.method() === 'GET' && matches(url.searchParams)
  })
}

function main(page: Page) {
  return page.getByRole('main')
}

function heading(page: Page, name: string) {
  return main(page).getByRole('heading', { level: 1, name, exact: true })
}

function sourceFilter(page: Page) {
  return main(page).getByRole('combobox', { name: 'Source', exact: true })
}

function listItem(page: Page, name: string) {
  return main(page).getByRole('listitem').filter({ has: page.getByRole('link', { name, exact: true }) })
}

function exerciseLinks(page: Page) {
  return main(page).getByRole('listitem').getByRole('link')
}

function deleteButton(page: Page) {
  return main(page).getByRole('button', { name: 'Delete', exact: true })
}

function confirmation(page: Page) {
  return page.getByRole('alertdialog', { name: 'Delete exercise', exact: true })
}

const form = {
  name: (page: Page) => main(page).getByRole('textbox', { name: 'Name', exact: true }),
  choice: (page: Page, name: 'Category' | 'Equipment' | 'Force' | 'Level' | 'Mechanic') =>
    main(page).getByRole('combobox', { name, exact: true }),
  muscle: (page: Page, group: 'Primary muscles' | 'Secondary muscles', muscle: string) =>
    main(page).getByRole('group', { name: group, exact: true }).getByRole('checkbox', { name: muscle, exact: true }),
  instructions: (page: Page) => main(page).getByRole('textbox', { name: 'Instructions', exact: true }),
}

const CHOICES = ['Level', 'Category', 'Force', 'Mechanic', 'Equipment'] as const

const CHOICE_FIELDS = {
  Level: 'level',
  Category: 'category',
  Force: 'force',
  Mechanic: 'mechanic',
  Equipment: 'equipment',
} as const

// Fills every control of the form from the new exercise.
async function fillNewExercise(page: Page) {
  const { input, typedInstructions } = NEW_EXERCISE
  await form.name(page).fill(input.name)
  for (const choice of CHOICES) {
    await form.choice(page, choice).selectOption(input[CHOICE_FIELDS[choice]])
  }
  for (const muscle of input.primaryMuscles) await form.muscle(page, 'Primary muscles', muscle).check()
  for (const muscle of input.secondaryMuscles) await form.muscle(page, 'Secondary muscles', muscle).check()
  await form.instructions(page).fill(typedInstructions)
}

async function expectAtPath(page: Page, pathname: string) {
  await expect(page).toHaveURL((url) => url.pathname === pathname)
}

async function expectTargetSize(control: Locator, label: string) {
  await expect(control, `${label} is visible`).toBeVisible()
  await expect
    .poll(async () => (await control.boundingBox())?.width ?? 0, { message: `${label} is at least 24 px wide` })
    .toBeGreaterThanOrEqual(MIN_TARGET)
  await expect
    .poll(async () => (await control.boundingBox())?.height ?? 0, { message: `${label} is at least 24 px tall` })
    .toBeGreaterThanOrEqual(MIN_TARGET)
  const box = await control.boundingBox()
  test.info().annotations.push({ type: 'target size', description: `${label}: ${box?.width} x ${box?.height}` })
}

// Every form control the contract names: Name, the five choices, each muscle checkbox in both groups,
// Instructions, the submit button and the Cancel link.
async function expectFormTargetSizes(page: Page, submit: 'Create exercise' | 'Save changes') {
  await expectTargetSize(form.name(page), 'Name')
  for (const choice of CHOICES) await expectTargetSize(form.choice(page, choice), choice)
  for (const group of ['Primary muscles', 'Secondary muscles'] as const) {
    for (const muscle of EXERCISE_MUSCLES) {
      await expectTargetSize(form.muscle(page, group, muscle), `${group} ${muscle}`)
    }
  }
  await expectTargetSize(form.instructions(page), 'Instructions')
  await expectTargetSize(main(page).getByRole('button', { name: submit, exact: true }), submit)
  await expectTargetSize(main(page).getByRole('link', { name: 'Cancel', exact: true }), 'Cancel link')
}

async function expectNoHorizontalScroll(page: Page) {
  await expect
    .poll(() =>
      page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth),
    )
    .toBe(0)
  const widths = await page.evaluate(
    () => `scrollWidth ${document.documentElement.scrollWidth}, clientWidth ${document.documentElement.clientWidth}`,
  )
  test.info().annotations.push({ type: 'layout width', description: widths })
}

test.use({ viewport: { width: NARROW_WIDTH, height: 800 } })

test('the stubbed extremes are the lengths the layout checks rely on', () => {
  expect(LONGEST_NAME).toHaveLength(58)
  expect(LONG_CUSTOM_NAME).toHaveLength(100)
  expect(LONG_STEP).toHaveLength(1000)
  expect(LONG_STEP.trim()).toBe(LONG_STEP)
})

test.describe('create', () => {
  test('New exercise with every control filled posts the input and opens the new custom exercise', async ({ page }) => {
    const writes = await signedIn(page, { exercises: [CATALOG_EXERCISE] })
    await page.goto('/exercises')

    await main(page).getByRole('link', { name: 'New exercise', exact: true }).click()
    await expectAtPath(page, '/exercises/new')
    await expect(heading(page, 'New exercise')).toBeVisible()
    await fillNewExercise(page)
    await main(page).getByRole('button', { name: 'Create exercise', exact: true }).click()

    await expectAtPath(page, `/exercises/${CREATED_ID}`)
    expect(writes).toEqual([
      { method: 'POST', path: EXERCISES_PATH, body: NEW_EXERCISE.input, requestedWith: 'XMLHttpRequest' },
    ])
    await expect(heading(page, NEW_EXERCISE.input.name)).toBeVisible()
    await expect(main(page).getByText('Custom', { exact: true })).toBeVisible()
  })

  test('a 409 shows the duplicate-name message on Name and keeps every typed value', async ({ page }) => {
    const writes = await signedIn(page, { exercises: [CATALOG_EXERCISE], createStatus: 409 })
    await page.goto('/exercises/new')
    await expect(heading(page, 'New exercise')).toBeVisible()

    await fillNewExercise(page)
    await main(page).getByRole('button', { name: 'Create exercise', exact: true }).click()

    await expect(form.name(page)).toHaveAccessibleDescription('You already have a custom exercise with this name.')
    await expect(form.name(page)).toHaveAttribute('aria-invalid', 'true')
    await expectAtPath(page, '/exercises/new')
    const { input, typedInstructions } = NEW_EXERCISE
    await expect(form.name(page)).toHaveValue(input.name)
    for (const choice of CHOICES) {
      await expect(form.choice(page, choice)).toHaveValue(input[CHOICE_FIELDS[choice]])
    }
    for (const group of ['Primary muscles', 'Secondary muscles'] as const) {
      const checked: readonly string[] = group === 'Primary muscles' ? input.primaryMuscles : input.secondaryMuscles
      for (const muscle of EXERCISE_MUSCLES) {
        await expect(form.muscle(page, group, muscle)).toBeChecked({ checked: checked.includes(muscle) })
      }
    }
    await expect(form.instructions(page)).toHaveValue(typedInstructions)
    expect(writes.map(({ method }) => method)).toEqual(['POST'])
  })
})

test.describe('edit', () => {
  test('Edit, a new name and Save changes put the change and open the detail showing the new name', async ({
    page,
  }) => {
    const writes = await signedIn(page, { exercises: [CATALOG_EXERCISE, CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()

    await main(page).getByRole('link', { name: 'Edit', exact: true }).click()
    await expectAtPath(page, `/exercises/${CUSTOM_EXERCISE.id}/edit`)
    await expect(form.name(page)).toHaveValue(CUSTOM_EXERCISE.name)
    await form.name(page).fill('Banded Face Pull')
    await main(page).getByRole('button', { name: 'Save changes', exact: true }).click()

    await expectAtPath(page, `/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, 'Banded Face Pull')).toBeVisible()
    // The detail shows the saved name only after the PUT answered, so the request is recorded.
    expect(writes).toEqual([
      {
        method: 'PUT',
        path: `${EXERCISES_PATH}/${CUSTOM_EXERCISE.id}`,
        body: { ...inputOf(CUSTOM_EXERCISE), name: 'Banded Face Pull' },
        requestedWith: 'XMLHttpRequest',
      },
    ])
  })
})

test.describe('delete', () => {
  test('Delete confirmed in the Delete exercise dialog sends one DELETE and returns to /exercises', async ({ page }) => {
    const writes = await signedIn(page, { exercises: [CATALOG_EXERCISE, CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()

    await deleteButton(page).click()
    await expect(confirmation(page)).toContainText(CUSTOM_EXERCISE.name)
    await confirmation(page).getByRole('button', { name: 'Delete', exact: true }).click()

    await expectAtPath(page, '/exercises')
    await expect(exerciseLinks(page)).toHaveText([LONGEST_NAME])
    expect(writes).toEqual([
      {
        method: 'DELETE',
        path: `${EXERCISES_PATH}/${CUSTOM_EXERCISE.id}`,
        body: null,
        requestedWith: 'XMLHttpRequest',
      },
    ])
  })

  test('Cancel in the Delete exercise dialog keeps the exercise shown and sends no DELETE', async ({ page }) => {
    const writes = await signedIn(page, { exercises: [CATALOG_EXERCISE, CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()

    await deleteButton(page).click()
    await confirmation(page).getByRole('button', { name: 'Cancel', exact: true }).click()

    await expect(confirmation(page)).toBeHidden()
    await expectAtPath(page, `/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()
    expect(writes).toEqual([])
  })
})

test.describe('source filter', () => {
  test('Mine, Catalog and All request source=mine, source=catalog and no source, and keep it in the URL', async ({
    page,
  }) => {
    await signedIn(page, { exercises: [CATALOG_EXERCISE, CUSTOM_EXERCISE] })
    await page.goto('/exercises')
    await expect(exerciseLinks(page)).toHaveText([CUSTOM_EXERCISE.name, LONGEST_NAME])

    const mine = waitForListRequest(page, (query) => query.get('source') === 'mine')
    await sourceFilter(page).selectOption({ label: 'Mine' })
    await mine
    await expect(page).toHaveURL((url) => url.searchParams.get('source') === 'mine')
    await expect(exerciseLinks(page)).toHaveText([CUSTOM_EXERCISE.name])
    await expect(listItem(page, CUSTOM_EXERCISE.name).getByText('Custom', { exact: true })).toBeVisible()

    const catalog = waitForListRequest(page, (query) => query.get('source') === 'catalog')
    await sourceFilter(page).selectOption({ label: 'Catalog' })
    await catalog
    await expect(page).toHaveURL((url) => url.searchParams.get('source') === 'catalog')
    await expect(exerciseLinks(page)).toHaveText([LONGEST_NAME])

    const all = waitForListRequest(page, (query) => !query.has('source'))
    await sourceFilter(page).selectOption({ label: 'All' })
    await all
    await expect(page).toHaveURL((url) => url.pathname === '/exercises' && !url.searchParams.has('source'))
    await expect(exerciseLinks(page)).toHaveText([CUSTOM_EXERCISE.name, LONGEST_NAME])
  })
})

test.describe('focus', () => {
  test('submitting the empty create form moves focus to Name and sends nothing', async ({ page }) => {
    const writes = await signedIn(page, { exercises: [] })
    await page.goto('/exercises/new')
    await expect(heading(page, 'New exercise')).toBeVisible()

    await main(page).getByRole('button', { name: 'Create exercise', exact: true }).click()

    await expect(form.name(page)).toHaveAccessibleDescription('Enter a name.')
    await expect(form.name(page)).toBeFocused()
    expect(writes).toEqual([])
  })

  test('opening the delete confirmation focuses its Cancel, and Cancel returns focus to Delete', async ({ page }) => {
    await signedIn(page, { exercises: [CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${CUSTOM_EXERCISE.id}`)
    await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()

    await deleteButton(page).click()

    const cancel = confirmation(page).getByRole('button', { name: 'Cancel', exact: true })
    await expect(cancel).toBeFocused()
    await cancel.click()
    await expect(confirmation(page)).toBeHidden()
    await expect(deleteButton(page)).toBeFocused()
  })
})

for (const width of [NARROW_WIDTH, 1280]) {
  test.describe(`target size at ${width} px`, () => {
    test.use({ viewport: { width, height: 800 } })

    test('the list Source combobox and New exercise link are at least 24 by 24 px', async ({ page }) => {
      await signedIn(page, { exercises: [CATALOG_EXERCISE, CUSTOM_EXERCISE] })
      await page.goto('/exercises')
      await expect(exerciseLinks(page)).toHaveText([CUSTOM_EXERCISE.name, LONGEST_NAME])

      await expectTargetSize(sourceFilter(page), 'Source')
      await expectTargetSize(main(page).getByRole('link', { name: 'New exercise', exact: true }), 'New exercise')
    })

    test('every create form control is at least 24 by 24 px', async ({ page }) => {
      await signedIn(page, { exercises: [] })
      await page.goto('/exercises/new')
      await expect(heading(page, 'New exercise')).toBeVisible()

      await expectFormTargetSizes(page, 'Create exercise')
    })

    test('every edit form control is at least 24 by 24 px', async ({ page }) => {
      await signedIn(page, { exercises: [CUSTOM_EXERCISE] })
      await page.goto(`/exercises/${CUSTOM_EXERCISE.id}/edit`)
      await expect(form.name(page)).toHaveValue(CUSTOM_EXERCISE.name)

      await expectFormTargetSizes(page, 'Save changes')
    })

    test('Edit, both Delete buttons and Cancel on a custom exercise with its confirmation open are at least 24 by 24 px', async ({
      page,
    }) => {
      await signedIn(page, { exercises: [CUSTOM_EXERCISE] })
      await page.goto(`/exercises/${CUSTOM_EXERCISE.id}`)
      await expect(heading(page, CUSTOM_EXERCISE.name)).toBeVisible()
      await deleteButton(page).click()
      await expect(confirmation(page)).toBeVisible()

      // The page's Delete precedes the dialog's in document order; the count shows both are matched.
      await expect(deleteButton(page)).toHaveCount(2)
      await expectTargetSize(main(page).getByRole('link', { name: 'Edit', exact: true }), 'Edit')
      await expectTargetSize(deleteButton(page).first(), 'page Delete')
      await expectTargetSize(confirmation(page).getByRole('button', { name: 'Delete', exact: true }), 'dialog Delete')
      await expectTargetSize(confirmation(page).getByRole('button', { name: 'Cancel', exact: true }), 'dialog Cancel')
    })
  })
}

test.describe('360 px layout', () => {
  test('the list holding a custom exercise and the longest seed name has no horizontal scroll', async ({ page }) => {
    await signedIn(page, { exercises: [CATALOG_EXERCISE, LONG_CUSTOM_EXERCISE] })
    await page.goto('/exercises')
    await expect(main(page).getByRole('link', { name: LONGEST_NAME, exact: true })).toBeVisible()
    await expect(listItem(page, LONG_CUSTOM_NAME).getByText('Custom', { exact: true })).toBeVisible()

    await expectNoHorizontalScroll(page)
  })

  test('the detail of a custom exercise with a 1000-character instruction has no horizontal scroll', async ({
    page,
  }) => {
    await signedIn(page, { exercises: [LONG_CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${LONG_CUSTOM_EXERCISE.id}`)
    await expect(heading(page, LONG_CUSTOM_NAME)).toBeVisible()
    await expect(main(page).getByText(LONG_STEP, { exact: true })).toBeVisible()

    await expectNoHorizontalScroll(page)
  })

  test('the create form showing a field error has no horizontal scroll', async ({ page }) => {
    await signedIn(page, { exercises: [] })
    await page.goto('/exercises/new')
    await main(page).getByRole('button', { name: 'Create exercise', exact: true }).click()
    await expect(form.name(page)).toHaveAccessibleDescription('Enter a name.')

    await expectNoHorizontalScroll(page)
  })

  test('the edit form has no horizontal scroll', async ({ page }) => {
    await signedIn(page, { exercises: [LONG_CUSTOM_EXERCISE] })
    await page.goto(`/exercises/${LONG_CUSTOM_EXERCISE.id}/edit`)
    await expect(form.name(page)).toHaveValue(LONG_CUSTOM_NAME)

    await expectNoHorizontalScroll(page)
  })
})
