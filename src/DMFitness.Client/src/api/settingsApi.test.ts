import { afterEach, describe, expect, it, vi } from 'vitest'

import type { UserSettings } from '../types/settings'

import { ApiError } from './client'
import { settingsApi } from './settingsApi'

const SETTINGS_URL = 'http://localhost:5080/api/settings'

const jsonResponse = (status: number, body: unknown, contentType = 'application/json') =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })

function stubFetch(response: () => Response) {
  const fetchMock = vi.fn().mockImplementation(async () => response())
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function onlyRequest(fetchMock: ReturnType<typeof vi.fn>) {
  expect(fetchMock).toHaveBeenCalledTimes(1)
  const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit | undefined]
  return { url, init, headers: new Headers(init?.headers) }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('settingsApi.get', () => {
  it('issues one GET to /api/settings and resolves the body on 200', async () => {
    const body: UserSettings = { weightUnit: 'lb' }
    const fetchMock = stubFetch(() => jsonResponse(200, body))

    const result = await settingsApi.get()

    const { url, init } = onlyRequest(fetchMock)
    expect(url).toBe(SETTINGS_URL)
    expect(init?.method ?? 'GET').toBe('GET')
    expect(result).toEqual(body)
  })
})

describe('settingsApi.update', () => {
  it('sends one PUT to /api/settings with exactly the input as the JSON body and resolves the 200 body', async () => {
    const body: UserSettings = { weightUnit: 'lb' }
    const fetchMock = stubFetch(() => jsonResponse(200, body))

    const result = await settingsApi.update({ weightUnit: 'lb' })

    const { url, init, headers } = onlyRequest(fetchMock)
    expect(url).toBe(SETTINGS_URL)
    expect(init?.method).toBe('PUT')
    expect(headers.get('X-Requested-With')).toBe('XMLHttpRequest')
    expect(headers.get('Content-Type')).toBe('application/json')
    expect(JSON.parse(init?.body as string)).toStrictEqual({ weightUnit: 'lb' })
    expect(result).toEqual(body)
  })

  it('rejects a 400 with an ApiError of status 400 whose problem errors are the response errors', async () => {
    const errors = { weightUnit: ['weightUnit must be kg or lb.'] }
    stubFetch(() =>
      jsonResponse(
        400,
        { title: 'One or more validation errors occurred.', status: 400, errors },
        'application/problem+json',
      ),
    )

    const error = await settingsApi.update({ weightUnit: 'lb' }).catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(400)
    expect((error as ApiError).problem?.errors).toEqual(errors)
  })
})
