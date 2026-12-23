import { afterEach, describe, expect, it, vi } from 'vitest'

import type { Exercise, ExerciseListParams, ExercisePage } from '../types/exercise'

import { exerciseListQueryOptions, exerciseQueryOptions, exercisesQueryKey } from './exerciseQueries'

const BASE = 'http://localhost:5080'

const jsonResponse = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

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

// The factories' queryFn ignore their context, so the test calls them without one.
function callQueryFn(queryFn: unknown): unknown {
  return (queryFn as () => unknown)()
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
  isCustom: false,
}

afterEach(() => {
  vi.unstubAllGlobals()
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

describe('exercisesQueryKey', () => {
  it('equals exercises', () => {
    expect(exercisesQueryKey).toEqual(['exercises'])
  })

  it('is a prefix of the list key and of the detail key', () => {
    const listKey = exerciseListQueryOptions({ source: 'mine', page: 2 }).queryKey
    const detailKey = exerciseQueryOptions('x').queryKey

    expect(listKey.slice(0, exercisesQueryKey.length)).toEqual(exercisesQueryKey)
    expect(detailKey.slice(0, exercisesQueryKey.length)).toEqual(exercisesQueryKey)
  })
})
