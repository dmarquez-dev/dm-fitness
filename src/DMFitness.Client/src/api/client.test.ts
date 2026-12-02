import { afterEach, describe, expect, it, vi } from 'vitest'

import { ApiError, apiClient } from './client'

const noContent = () => new Response(null, { status: 204 })

function stubFetch(response: () => Response) {
  const fetchMock = vi.fn().mockImplementation(async () => response())
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function onlyCall(fetchMock: ReturnType<typeof vi.fn>) {
  expect(fetchMock).toHaveBeenCalledTimes(1)
  const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
  return { url, init, headers: new Headers(init.headers) }
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('apiClient', () => {
  it('sends a GET with credentials included and no X-CSRF header', async () => {
    const fetchMock = stubFetch(
      () => new Response(JSON.stringify({ ok: true }), { status: 200, headers: { 'Content-Type': 'application/json' } }),
    )

    await apiClient.get('/api/things')

    const { url, init, headers } = onlyCall(fetchMock)
    expect(url).toBe('http://localhost:5080/api/things')
    expect(init.method).toBe('GET')
    expect(init.credentials).toBe('include')
    expect(headers.has('X-CSRF')).toBe(false)
  })

  it('sends a POST with a body with credentials included, X-CSRF 1 and a JSON content type', async () => {
    const fetchMock = stubFetch(noContent)

    await apiClient.post('/api/things', { name: 'a' })

    const { init, headers } = onlyCall(fetchMock)
    expect(init.method).toBe('POST')
    expect(init.credentials).toBe('include')
    expect(headers.get('X-CSRF')).toBe('1')
    expect(headers.get('Content-Type')).toBe('application/json')
    expect(init.body).toBe(JSON.stringify({ name: 'a' }))
  })

  it('sends a PATCH with credentials included and X-CSRF 1', async () => {
    const fetchMock = stubFetch(noContent)

    await apiClient.patch('/api/things/1', { name: 'b' })

    const { init, headers } = onlyCall(fetchMock)
    expect(init.method).toBe('PATCH')
    expect(init.credentials).toBe('include')
    expect(headers.get('X-CSRF')).toBe('1')
  })

  it('sends a DELETE with credentials included and X-CSRF 1', async () => {
    const fetchMock = stubFetch(noContent)

    await apiClient.delete('/api/things/1')

    const { init, headers } = onlyCall(fetchMock)
    expect(init.method).toBe('DELETE')
    expect(init.credentials).toBe('include')
    expect(headers.get('X-CSRF')).toBe('1')
  })

  it('throws an ApiError with the ProblemDetails body on a non-2xx response', async () => {
    stubFetch(
      () =>
        new Response(JSON.stringify({ title: 'Not Found', status: 404 }), {
          status: 404,
          headers: { 'Content-Type': 'application/problem+json' },
        }),
    )

    const error = await apiClient.get('/api/things/1').catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 404, problem: { title: 'Not Found' } })
  })
})
