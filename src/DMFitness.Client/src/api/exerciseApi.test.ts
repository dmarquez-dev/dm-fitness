import { afterEach, describe, expect, it, vi } from 'vitest'

import type { Exercise, ExerciseInput, ExerciseListParams, ExercisePage } from '../types/exercise'

import { ApiError } from './client'
import { exerciseApi } from './exerciseApi'

const BASE = 'http://localhost:5080'

const jsonResponse = (status: number, body: unknown, contentType = 'application/json') =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })

const problemResponse = (status: number, body: unknown) => jsonResponse(status, body, 'application/problem+json')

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

function onlyRequest(fetchMock: ReturnType<typeof vi.fn>) {
  const path = requestedPath(fetchMock)
  const [, init] = fetchMock.mock.calls[0] as [string, RequestInit]
  return { path, init, headers: new Headers(init.headers) }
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

const customId = '3f2504e0-4f89-41d3-9a0c-0305e82c3301'

const input: ExerciseInput = {
  name: 'Garage Row',
  force: 'pull',
  level: 'intermediate',
  mechanic: null,
  equipment: 'dumbbell',
  primaryMuscles: ['middle back'],
  secondaryMuscles: [],
  instructions: ['Brace.', 'Row.'],
  category: 'strength',
}

const saved: Exercise = { id: customId, ...input, isCustom: true }

const validationErrors = { name: ['Name is required.'], instructions: ['A step is blank.'] }

const validationProblem = {
  title: 'One or more validation errors occurred.',
  status: 400,
  errors: validationErrors,
}

const conflictProblem = { title: 'Conflict', status: 409, detail: 'You already have a custom exercise with this name.' }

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

  it('requests all eight params in the order search, muscle, equipment, level, category, source, page, pageSize', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))
    // Keys deliberately given in reverse order: the request order must not follow the object's.
    const params: ExerciseListParams = {
      pageSize: 20,
      page: 2,
      source: 'mine',
      category: 'strength',
      level: 'beginner',
      equipment: 'barbell',
      muscle: 'biceps',
      search: 'curl',
    }

    await exerciseApi.list(params)

    expect(requestedPath(fetchMock)).toBe(
      '/api/exercises?search=curl&muscle=biceps&equipment=barbell&level=beginner&category=strength&source=mine&page=2&pageSize=20',
    )
  })

  it('omits source when it is undefined', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, emptyPage))

    await exerciseApi.list({ search: 'curl', source: undefined, page: 1 })

    expect(requestedPath(fetchMock)).toBe('/api/exercises?search=curl&page=1')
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

describe('exerciseApi.create', () => {
  it('sends a POST to /api/exercises with the input as the JSON body and resolves the 201 body', async () => {
    const fetchMock = stubFetch(() => jsonResponse(201, saved))

    const result = await exerciseApi.create(input)

    const { path, init, headers } = onlyRequest(fetchMock)
    expect(path).toBe('/api/exercises')
    expect(init.method).toBe('POST')
    expect(headers.get('X-Requested-With')).toBe('XMLHttpRequest')
    expect(headers.get('Content-Type')).toBe('application/json')
    expect(JSON.parse(init.body as string)).toEqual(input)
    expect(result).toEqual(saved)
  })

  it('rejects a 400 with an ApiError of status 400 whose problem errors are the response errors', async () => {
    stubFetch(() => problemResponse(400, validationProblem))

    const error = await exerciseApi.create(input).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(400)
    expect((error as ApiError).problem?.errors).toEqual(validationErrors)
  })

  it('rejects a 409 with an ApiError of status 409 carrying the conflict problem', async () => {
    stubFetch(() => problemResponse(409, conflictProblem))

    const error = await exerciseApi.create(input).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(409)
    expect((error as ApiError).problem?.detail).toBe(conflictProblem.detail)
  })
})

describe('exerciseApi.update', () => {
  it('sends a PUT to /api/exercises/{id} with the input as the JSON body and resolves the 200 body', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, saved))

    const result = await exerciseApi.update(customId, input)

    const { path, init, headers } = onlyRequest(fetchMock)
    expect(path).toBe(`/api/exercises/${customId}`)
    expect(init.method).toBe('PUT')
    expect(headers.get('X-Requested-With')).toBe('XMLHttpRequest')
    expect(headers.get('Content-Type')).toBe('application/json')
    expect(JSON.parse(init.body as string)).toEqual(input)
    expect(result).toEqual(saved)
  })

  it('encodes the id so update("a/b") requests /api/exercises/a%2Fb', async () => {
    const fetchMock = stubFetch(() => jsonResponse(200, saved))

    await exerciseApi.update('a/b', input)

    expect(requestedPath(fetchMock)).toBe('/api/exercises/a%2Fb')
  })

  it('rejects a 404 with an ApiError of status 404 rather than resolving null', async () => {
    stubFetch(() => problemResponse(404, { title: 'Not Found', status: 404, detail: 'Exercise not found.' }))

    const error = await exerciseApi.update(customId, input).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(404)
  })

  it('rejects a 400 with an ApiError of status 400 whose problem errors are the response errors', async () => {
    stubFetch(() => problemResponse(400, validationProblem))

    const error = await exerciseApi.update(customId, input).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(400)
    expect((error as ApiError).problem?.errors).toEqual(validationErrors)
  })

  it('rejects a 409 with an ApiError of status 409 carrying the conflict problem', async () => {
    stubFetch(() => problemResponse(409, conflictProblem))

    const error = await exerciseApi.update(customId, input).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(409)
    expect((error as ApiError).problem?.detail).toBe(conflictProblem.detail)
  })
})

describe('exerciseApi.remove', () => {
  it('sends a DELETE to /api/exercises/{id} with X-Requested-With XMLHttpRequest and resolves undefined on 204', async () => {
    const fetchMock = stubFetch(() => new Response(null, { status: 204 }))

    const result = await exerciseApi.remove(customId)

    const { path, init, headers } = onlyRequest(fetchMock)
    expect(path).toBe(`/api/exercises/${customId}`)
    expect(init.method).toBe('DELETE')
    expect(headers.get('X-Requested-With')).toBe('XMLHttpRequest')
    expect(result).toBeUndefined()
  })

  it('encodes the id so remove("a/b") requests /api/exercises/a%2Fb', async () => {
    const fetchMock = stubFetch(() => new Response(null, { status: 204 }))

    await exerciseApi.remove('a/b')

    expect(requestedPath(fetchMock)).toBe('/api/exercises/a%2Fb')
  })

  it('rejects a 404 with an ApiError of status 404', async () => {
    stubFetch(() => problemResponse(404, { title: 'Not Found', status: 404, detail: 'Exercise not found.' }))

    const error = await exerciseApi.remove(customId).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(404)
  })
})
