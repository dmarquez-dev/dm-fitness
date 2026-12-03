import { afterEach, describe, expect, it, vi } from 'vitest'

import type { Exercise, ExerciseListParams, ExercisePage } from '../types/exercise'

import { ApiError } from './client'
import { exerciseApi } from './exerciseApi'
import { exerciseListQueryOptions, exerciseQueryOptions } from './exerciseQueries'

const BASE = 'http://localhost:5080'

const jsonResponse = (status: number, body: unknown, contentType = 'application/json') =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })

function stubFetch(response: () => Response) {
  const fetchMock = vi.fn().mockImplementation(async () => response())
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function requestedPath(fetchMock: ReturnType<typeof vi.fn>): string {
  expect(fetchMock).toHaveBeenCalledTimes(1)
  const [url] = fetchMock.mock.calls[0] as [string, RequestInit]
  expect(url.startsWith(BASE)).toBe(true)
  return url.slice(BASE.length)
}

const emptyPage: ExercisePage = { items: [], page: 1, pageSize: 20, totalCount: 0 }

const exercise: Exercise = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  force: 'pull',
  level: 'beginner',
  mechanic: 'isolation',
  equipment: 'barbell',
  primaryMuscles: ['biceps'],
  secondaryMuscles: ['forearms'],
  instructions: ['Stand up.', 'Curl the bar.'],
  category: 'strength',
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('exerciseApi.list', () => {
  it('requests exactly /api/exercises when no params are given and resolves the body on 200', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))

    const result = await exerciseApi.list({})

    expect(requestedPath(fetchMock)).toBe('/api/exercises')
    expect(result).toEqual(emptyPage)
  })

  it('requests all seven params in the order search, muscle, equipment, level, category, page, pageSize', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))
    // Keys deliberately given in reverse order: the request order must not follow the object's.
    const params: ExerciseListParams = {
      pageSize: 20,
      page: 2,
      category: 'strength',
      level: 'beginner',
      equipment: 'barbell',
      muscle: 'biceps',
      search: 'curl',
    }

    await exerciseApi.list(params)

    expect(requestedPath(fetchMock)).toBe(
      '/api/exercises?search=curl&muscle=biceps&equipment=barbell&level=beginner&category=strength&page=2&pageSize=20',
    )
  })

  it('omits undefined params and string params that are empty or whitespace', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))

    await exerciseApi.list({
      search: '   ',
      muscle: '',
      equipment: undefined,
      level: '\t',
      category: 'cardio',
      page: undefined,
      pageSize: 10,
    })

    expect(requestedPath(fetchMock)).toBe('/api/exercises?category=cardio&pageSize=10')
  })

  it('URL-encodes values so a search of "a&b c" is sent as search=a%26b+c', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))

    await exerciseApi.list({ search: 'a&b c' })

    expect(requestedPath(fetchMock)).toBe('/api/exercises?search=a%26b+c')
  })

  it('rejects with an ApiError of status 400 carrying the ProblemDetails errors on a 400', async () => {
    const errors = { pageSize: ['pageSize must be between 1 and 100.'] }
    stubFetch(() =>
      jsonResponse(400, { title: 'One or more validation errors occurred.', status: 400, errors }, 'application/problem+json'),
    )

    const error = await exerciseApi.list({ pageSize: 500 }).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 400, problem: { errors } })
  })
})

describe('exerciseApi.get', () => {
  it('resolves the body on 200', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, exercise))

    const result = await exerciseApi.get('Barbell_Curl')

    expect(requestedPath(fetchMock)).toBe('/api/exercises/Barbell_Curl')
    expect(result).toEqual(exercise)
  })

  it('resolves null on a 404', async () => {
    stubFetch(() => jsonResponse(404, { title: 'Not Found', status: 404 }, 'application/problem+json'))

    await expect(exerciseApi.get('missing')).resolves.toBeNull()
  })

  it('rejects with an ApiError of status 500 on a 500', async () => {
    stubFetch(() => jsonResponse(500, { title: 'Server error', status: 500 }, 'application/problem+json'))

    const error = await exerciseApi.get('Barbell_Curl').catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 500 })
  })

  it('rejects when fetch itself rejects', async () => {
    const networkError = new TypeError('Failed to fetch')
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(networkError))

    await expect(exerciseApi.get('Barbell_Curl')).rejects.toBe(networkError)
  })

  it('encodes the id so get("a/b") requests /api/exercises/a%2Fb', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, exercise))

    await exerciseApi.get('a/b')

    expect(requestedPath(fetchMock)).toBe('/api/exercises/a%2Fb')
  })
})

describe('exercise query options', () => {
  it('keys the list query as exercises, list, params and fetches through exerciseApi.list', async () => {
    const params: ExerciseListParams = { search: 'curl', page: 1 }
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))

    const options = exerciseListQueryOptions(params)

    expect(options.queryKey).toEqual(['exercises', 'list', params])
    expect(options.queryFn).toBeTypeOf('function')
    await expect(Promise.resolve(callQueryFn(options.queryFn))).resolves.toEqual(emptyPage)
    expect(requestedPath(fetchMock)).toBe('/api/exercises?search=curl&page=1')
  })

  it('keys the detail query as exercises, id and fetches through exerciseApi.get', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, exercise))

    const options = exerciseQueryOptions('x')

    expect(options.queryKey).toEqual(['exercises', 'x'])
    await expect(Promise.resolve(callQueryFn(options.queryFn))).resolves.toEqual(exercise)
    expect(requestedPath(fetchMock)).toBe('/api/exercises/x')
  })
})

// The factories' queryFn ignore their context, so the test calls them without one.
function callQueryFn(queryFn: unknown): unknown {
  return (queryFn as () => unknown)()
}
