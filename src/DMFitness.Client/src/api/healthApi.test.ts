import { afterEach, describe, expect, it, vi } from 'vitest'

import type { HealthResponse } from '../types/health'

import { healthApi } from './healthApi'

const jsonResponse = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('healthApi.get', () => {
  it('issues one GET to the API health endpoint and resolves to the parsed body on 200', async () => {
    const body: HealthResponse = { status: 'Healthy', checks: [{ name: 'self', status: 'Healthy' }] }
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(200, body))
    vi.stubGlobal('fetch', fetchMock)

    const result = await healthApi.get()

    expect(fetchMock).toHaveBeenCalledTimes(1)
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit | undefined]
    expect(url).toBe('http://localhost:5080/health')
    expect(init?.method ?? 'GET').toBe('GET')
    expect(result).toEqual(body)
  })

  it('rejects when the response status is 503', async () => {
    const body: HealthResponse = { status: 'Unhealthy', checks: [] }
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse(503, body)))

    await expect(healthApi.get()).rejects.toMatchObject({ status: 503 })
  })

  it('rejects when fetch itself rejects', async () => {
    const networkError = new TypeError('Failed to fetch')
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(networkError))

    await expect(healthApi.get()).rejects.toBe(networkError)
  })
})
