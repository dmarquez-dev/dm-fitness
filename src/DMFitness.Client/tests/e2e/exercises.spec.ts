import { expect, type Locator, type Page, type Request, type Route, test } from '@playwright/test'

import type { CurrentUser } from '../../src/types/auth'
import type { Exercise, ExercisePage, ExerciseSummary } from '../../src/types/exercise'
import {
  API_LOGIN_PATH,
  API_ORIGIN,
  APP_ORIGIN,
  CORS_HEADERS,
  stubApiNavigations,
  stubHealth,
  stubSignedIn,
  stubSignedOut,
  waitForApiNavigation,
} from './fixtures/api'

const user: CurrentUser = { sub: 'user-123', name: 'Dana Marsh', email: 'dana.marsh@example.com' }

// The longest exercise name in the seed (58 characters).
const LONGEST_NAME = 'Lying Close-Grip Barbell Triceps Extension Behind The Head'

// The seed's longest instruction (744 characters) and the seed instruction holding its longest word
// (`wider-than-shoulder-width`). No single seed instruction has both, so the first instruction below
// joins them and is cut to 744 characters: one instruction of the longest length with the longest word.
const SEED_LONGEST_INSTRUCTION =
  'For this exercise you will need to use a leg extension machine. First choose your weight and sit on the machine with your legs under the pad (feet pointed forward) and the hands holding the side bars. This will be your starting position. Tip: You will need to adjust the pad so that it falls on top of your lower leg (just above your feet). Also, make sure that your legs form a 90-degree angle between the lower and upper leg. If the angle is less than 90-degrees then that means the knee is over the toes which in turn creates undue stress at the knee joint. If the machine is designed that way, either look for another machine or just make sure that when you start executing the exercise you stop going down once you hit the 90-degree angle.'
const SEED_LONGEST_WORD_INSTRUCTION =
  'Step away from the rack and position your legs using a wider-than-shoulder-width stance with the toes slightly pointed out. Keep your head up at all times as looking down will get you off balance, and also maintain a straight back. This will be your starting position.'
const LONG_INSTRUCTION = `${SEED_LONGEST_WORD_INSTRUCTION} ${SEED_LONGEST_INSTRUCTION}`.slice(0, 744)

const CATALOG: ExerciseSummary[] = [
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d01',
    name: 'Barbell Curl',
    level: 'beginner',
    category: 'strength',
    equipment: 'barbell',
    primaryMuscles: ['biceps'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d02',
    name: 'Clean and Jerk',
    level: 'expert',
    category: 'olympic weightlifting',
    equipment: 'barbell',
    primaryMuscles: ['shoulders'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d03',
    name: 'Hammer Curls',
    level: 'beginner',
    category: 'strength',
    equipment: 'dumbbell',
    primaryMuscles: ['biceps'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d04',
    name: 'Leg Extensions',
    level: 'beginner',
    category: 'strength',
    equipment: 'machine',
    primaryMuscles: ['quadriceps'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d05',
    name: LONGEST_NAME,
    level: 'intermediate',
    category: 'strength',
    equipment: 'barbell',
    primaryMuscles: ['triceps'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d06',
    name: 'Rope Jumping',
    level: 'intermediate',
    category: 'cardio',
    equipment: 'other',
    primaryMuscles: ['quadriceps'],
    isCustom: false,
  },
  {
    id: '0b6f3c1e-2a44-4c1d-9f0e-1d2a3b4c5d07',
    name: 'Spider Curl',
    level: 'beginner',
    category: 'strength',
    equipment: 'e-z curl bar',
    primaryMuscles: ['biceps'],
    isCustom: false,
  },
]

const CURL_NAMES = ['Barbell Curl', 'Hammer Curls', 'Spider Curl']

function summary(name: string): ExerciseSummary {
  const found = CATALOG.find((exercise) => exercise.name === name)
  if (!found) throw new Error(`No stubbed exercise named ${name}`)
  return found
}

const longest = summary(LONGEST_NAME)

// The detail of the longest-named exercise carries the long instructions, so one screen holds both.
function detailOf(exercise: ExerciseSummary): Exercise {
  return {
    ...exercise,
    force: 'push',
    mechanic: 'isolation',
    secondaryMuscles: [],
    instructions:
      exercise.id === longest.id
        ? [LONG_INSTRUCTION, SEED_LONGEST_INSTRUCTION]
        : [`Perform ${exercise.name} with control.`, 'Repeat for the recommended amount of repetitions.'],
  }
}

function byName(a: ExerciseSummary, b: ExerciseSummary) {
  const left = a.name.toLowerCase()
  const right = b.name.toLowerCase()
  return left < right ? -1 : left > right ? 1 : 0
}

// GET /api/exercises: every supplied filter combines with AND, search is a case-insensitive
// substring of the name, items are ordered by name and paged.
function listPage(query: URLSearchParams): ExercisePage {
  const search = (query.get('search') ?? '').trim().toLowerCase()
  const muscle = query.get('muscle') ?? ''
  const equipment = query.get('equipment') ?? ''
  const level = query.get('level') ?? ''
  const category = query.get('category') ?? ''
  const page = Number(query.get('page') ?? '1')
  const pageSize = Number(query.get('pageSize') ?? '20')

  const matching = CATALOG.filter(
    (exercise) =>
      (search === '' || exercise.name.toLowerCase().includes(search)) &&
      (muscle === '' || exercise.primaryMuscles.includes(muscle)) &&
      (equipment === '' || exercise.equipment === equipment) &&
      (level === '' || exercise.level === level) &&
      (category === '' || exercise.category === category),
  ).sort(byName)

  return {
    items: matching.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    totalCount: matching.length,
  }
}

const EXERCISES_PATH = '/api/exercises'

function isExercisesUrl(url: URL) {
  return url.origin === API_ORIGIN && (url.pathname === EXERCISES_PATH || url.pathname.startsWith(`${EXERCISES_PATH}/`))
}

function answerExercises(route: Route) {
  const url = new URL(route.request().url())
  if (url.pathname === EXERCISES_PATH) {
    return route.fulfill({ status: 200, headers: CORS_HEADERS, json: listPage(url.searchParams) })
  }
  const id = decodeURIComponent(url.pathname.slice(EXERCISES_PATH.length + 1))
  const exercise = CATALOG.find((candidate) => candidate.id === id)
  return exercise
    ? route.fulfill({ status: 200, headers: CORS_HEADERS, json: detailOf(exercise) })
    : route.fulfill({
        status: 404,
        headers: { ...CORS_HEADERS, 'Content-Type': 'application/problem+json' },
        body: JSON.stringify({ title: 'Not Found', status: 404 }),
      })
}

function stubExercises(page: Page) {
  return page.route(isExercisesUrl, answerExercises)
}

async function signedIn(page: Page) {
  await stubSignedIn(page, user)
  await stubHealth(page)
  await stubExercises(page)
}

// Resolves with the next list request whose query string carries every given parameter.
function waitForListRequest(page: Page, expected: Record<string, string>) {
  return page.waitForRequest((request: Request) => {
    const url = new URL(request.url())
    return (
      url.origin === API_ORIGIN &&
      url.pathname === EXERCISES_PATH &&
      Object.entries(expected).every(([key, value]) => url.searchParams.get(key) === value)
    )
  })
}

function searchBox(page: Page) {
  return page.getByRole('main').getByRole('searchbox', { name: 'Search exercises', exact: true })
}

function filter(page: Page, name: 'Category' | 'Equipment' | 'Level' | 'Muscle') {
  return page.getByRole('main').getByRole('combobox', { name, exact: true })
}

function exerciseLinks(page: Page) {
  return page.getByRole('main').getByRole('listitem').getByRole('link')
}

function exerciseLink(page: Page, name: string) {
  return page.getByRole('main').getByRole('link', { name, exact: true })
}

function detailHeading(page: Page, name: string) {
  return page.getByRole('main').getByRole('heading', { level: 1, name, exact: true })
}

async function expectAtPath(page: Page, pathname: string) {
  await expect(page).toHaveURL((url) => url.pathname === pathname)
}

async function expectNoHorizontalScroll(page: Page) {
  await expect
    .poll(() =>
      page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth),
    )
    .toBeLessThanOrEqual(0)
}

// Presses Tab until the target holds focus, failing if it is not reached within the page's controls.
async function tabTo(page: Page, target: Locator) {
  for (let presses = 0; presses < 40; presses++) {
    await page.keyboard.press('Tab')
    if (await target.evaluate((element) => element === document.activeElement)) return
  }
  await expect(target).toBeFocused()
}

const CONTROL_ROLES = ['link', 'button', 'searchbox', 'textbox', 'combobox'] as const

// Every link, button, search box, text box and combo box in the banner and main must have a non-empty
// accessible name. Returns how many controls were checked, so a caller can tell the check was not empty.
async function expectEveryControlNamed(page: Page) {
  let checked = 0
  for (const region of [page.getByRole('banner'), page.getByRole('main')]) {
    for (const role of CONTROL_ROLES) {
      for (const control of await region.getByRole(role).all()) {
        await expect(control, `a ${role} has an empty accessible name`).toHaveAccessibleName(/\S/)
        checked++
      }
    }
  }
  return checked
}

test.use({ viewport: { width: 320, height: 800 } })

test('the stubbed seed extremes are the lengths the layout checks rely on', () => {
  expect(LONGEST_NAME).toHaveLength(58)
  expect(SEED_LONGEST_INSTRUCTION).toHaveLength(744)
  expect(LONG_INSTRUCTION).toHaveLength(744)
  expect(LONG_INSTRUCTION).toContain('wider-than-shoulder-width')
})

test.describe('browse, search and filter', () => {
  test('opens the catalog from the header Exercises link and lists the exercises as links', async ({ page }) => {
    await signedIn(page)
    await page.goto('/')

    await page
      .getByRole('banner')
      .getByRole('navigation', { name: 'Main', exact: true })
      .getByRole('link', { name: 'Exercises', exact: true })
      .click()

    await expectAtPath(page, '/exercises')
    await expect(exerciseLinks(page)).toHaveText([...CATALOG].sort(byName).map((exercise) => exercise.name))
  })

  test('searching curl with Enter requests search=curl and lists only the matching names', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()

    await searchBox(page).fill('curl')
    const request = waitForListRequest(page, { search: 'curl' })
    await searchBox(page).press('Enter')

    expect(new URL((await request).url()).searchParams.get('search')).toBe('curl')
    await expect(exerciseLinks(page)).toHaveText(CURL_NAMES)
  })

  test('selecting expert in Level requests level=expert and lists only expert exercises', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()

    const request = waitForListRequest(page, { level: 'expert' })
    await filter(page, 'Level').selectOption('expert')

    expect(new URL((await request).url()).searchParams.get('level')).toBe('expert')
    await expect(exerciseLinks(page)).toHaveText(['Clean and Jerk'])
    await expect(page.getByRole('main').getByRole('status')).toHaveText('1 exercise')
  })

  test('loading a deep link shows its search and level in the controls and requests both', async ({ page }) => {
    await signedIn(page)

    const request = waitForListRequest(page, { search: 'curl', level: 'beginner' })
    await page.goto('/exercises?search=curl&level=beginner')

    const query = new URL((await request).url()).searchParams
    expect(query.get('search')).toBe('curl')
    expect(query.get('level')).toBe('beginner')
    await expect(searchBox(page)).toHaveValue('curl')
    await expect(filter(page, 'Level')).toHaveValue('beginner')
    await expect(exerciseLinks(page)).toHaveText(CURL_NAMES)
  })
})

test.describe('detail', () => {
  test('opening an exercise link goes to /exercises/<id> with its name as the heading and its instructions', async ({
    page,
  }) => {
    await signedIn(page)
    await page.goto('/exercises')

    await exerciseLink(page, LONGEST_NAME).click()

    await expectAtPath(page, `/exercises/${longest.id}`)
    await expect(detailHeading(page, LONGEST_NAME)).toBeVisible()
    for (const instruction of detailOf(longest).instructions) {
      await expect(page.getByRole('main').getByText(instruction, { exact: true })).toBeVisible()
    }
  })

  test('browser back from a detail opened from a searched list restores that search', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await searchBox(page).fill('curl')
    await searchBox(page).press('Enter')
    await expect(exerciseLinks(page)).toHaveText(CURL_NAMES)
    await exerciseLink(page, 'Hammer Curls').click()
    await expect(detailHeading(page, 'Hammer Curls')).toBeVisible()

    await page.goBack()

    await expectAtPath(page, '/exercises')
    await expect(page).toHaveURL((url) => url.searchParams.get('search') === 'curl')
    await expect(searchBox(page)).toHaveValue('curl')
    await expect(exerciseLinks(page)).toHaveText(CURL_NAMES)
  })

  test('shows Exercise not found when the API answers 404 for the id', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises/00000000-0000-0000-0000-000000000000')

    await expect(detailHeading(page, 'Exercise not found')).toBeVisible()
    await expect(page.getByRole('main').getByRole('link', { name: 'Back to exercises', exact: true })).toBeVisible()
  })
})

test.describe('failed list request', () => {
  test('shows the Could not load exercises alert when the API answers 500', async ({ page }) => {
    await stubSignedIn(page, user)
    await stubHealth(page)
    // The app retries a failed query once before showing its error state; every request gets 500.
    await page.route(isExercisesUrl, (route) =>
      route.fulfill({
        status: 500,
        headers: { ...CORS_HEADERS, 'Content-Type': 'application/problem+json' },
        body: JSON.stringify({ title: 'Internal Server Error', status: 500 }),
      }),
    )
    await page.goto('/exercises')

    await expect(page.getByRole('main').getByRole('alert')).toContainText('Could not load exercises')
    await expect(searchBox(page)).toBeEditable()
  })
})

test.describe('signed out', () => {
  test('visiting /exercises sends the browser to the API login with /exercises as returnUrl', async ({ page }) => {
    await stubApiNavigations(page)
    await stubSignedOut(page)

    const navigation = waitForApiNavigation(page)
    await page.goto('/exercises')

    const loginUrl = new URL((await navigation).url())
    expect(loginUrl.pathname).toBe(API_LOGIN_PATH)
    expect(new URL(loginUrl.searchParams.get('returnUrl') ?? '', APP_ORIGIN).pathname).toBe('/exercises')
  })

  test('visiting /exercises/<id> sends the browser to the API login with that page as returnUrl', async ({
    page,
  }) => {
    await stubApiNavigations(page)
    await stubSignedOut(page)

    const navigation = waitForApiNavigation(page)
    await page.goto(`/exercises/${longest.id}`)

    const loginUrl = new URL((await navigation).url())
    expect(loginUrl.pathname).toBe(API_LOGIN_PATH)
    expect(new URL(loginUrl.searchParams.get('returnUrl') ?? '', APP_ORIGIN).pathname).toBe(
      `/exercises/${longest.id}`,
    )
  })
})

test.describe('320 px layout', () => {
  test('the catalog has no horizontal scroll with the longest name listed', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()

    await expectNoHorizontalScroll(page)
  })

  test('the detail has no horizontal scroll with the 744-character instruction shown', async ({ page }) => {
    await signedIn(page)
    await page.goto(`/exercises/${longest.id}`)
    await expect(detailHeading(page, LONGEST_NAME)).toBeVisible()
    await expect(page.getByRole('main').getByText(LONG_INSTRUCTION, { exact: true })).toBeVisible()

    await expectNoHorizontalScroll(page)
  })
})

test.describe('accessible names', () => {
  test('every link, button, search box, text box and combo box on the catalog has a name', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()
    await expect(page.getByRole('main').getByRole('combobox')).toHaveCount(5)

    expect(await expectEveryControlNamed(page)).toBeGreaterThan(0)
  })

  test('every link, button, search box, text box and combo box on the detail has a name', async ({ page }) => {
    await signedIn(page)
    await page.goto(`/exercises/${longest.id}`)
    await expect(detailHeading(page, LONGEST_NAME)).toBeVisible()

    expect(await expectEveryControlNamed(page)).toBeGreaterThan(0)
  })
})

test.describe('keyboard only', () => {
  test('Tab reaches Search exercises with a visible focus outline, and typing then Enter requests the search', async ({
    page,
  }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()

    await tabTo(page, searchBox(page))

    await expect(searchBox(page)).toBeFocused()
    await expect.poll(() => searchBox(page).evaluate((element) => getComputedStyle(element).outlineStyle)).not.toBe(
      'none',
    )
    await page.keyboard.type('curl')
    const request = waitForListRequest(page, { search: 'curl' })
    await page.keyboard.press('Enter')

    expect(new URL((await request).url()).searchParams.get('search')).toBe('curl')
    await expect(exerciseLinks(page)).toHaveText(CURL_NAMES)
  })

  test('Tab reaches Category and ArrowDown changes it, requesting that category', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    await expect(exerciseLink(page, LONGEST_NAME)).toBeVisible()

    await tabTo(page, filter(page, 'Category'))
    const request = waitForListRequest(page, { category: 'cardio' })
    await page.keyboard.press('ArrowDown')

    expect(new URL((await request).url()).searchParams.get('category')).toBe('cardio')
    await expect(filter(page, 'Category')).toHaveValue('cardio')
    await expect(exerciseLinks(page)).toHaveText(['Rope Jumping'])
  })

  test('Tab reaches an exercise link and Enter opens its detail', async ({ page }) => {
    await signedIn(page)
    await page.goto('/exercises')
    const link = exerciseLink(page, 'Leg Extensions')
    await expect(link).toBeVisible()

    await tabTo(page, link)
    await page.keyboard.press('Enter')

    await expectAtPath(page, `/exercises/${summary('Leg Extensions').id}`)
    await expect(detailHeading(page, 'Leg Extensions')).toBeVisible()
  })
})
