import { afterEach, describe, expect, it, vi } from 'vitest'

import type { CurrentUser } from '../types/auth'

import { authApi } from './authApi'
import { ApiError } from './client'

const jsonResponse = (status: number, body: unknown, contentType = 'application/json') =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })

function stubFetch(response: () => Response) {
  const fetchMock = vi.fn().mockImplementation(async () => response())
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('authApi.me', () => {
  it('issues one GET to the API me endpoint and resolves to the body on 200', async () => {
    const user: CurrentUser = { sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' }
    const fetchMock = stubFetch(() => jsonResponse(200, user))

    const result = await authApi.me()

    expect(fetchMock).toHaveBeenCalledTimes(1)
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('http://localhost:5080/api/auth/me')
    expect(init.method).toBe('GET')
    expect(result).toEqual(user)
  })

  it('resolves to null on a 401', async () => {
    stubFetch(() => jsonResponse(401, { title: 'Unauthorized', status: 401 }, 'application/problem+json'))

    await expect(authApi.me()).resolves.toBeNull()
  })

  it('rejects with an ApiError of status 500 on a 500', async () => {
    stubFetch(() => jsonResponse(500, { title: 'Server error', status: 500 }, 'application/problem+json'))

    const error = await authApi.me().catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 500 })
  })

  it('rejects when fetch itself rejects', async () => {
    const networkError = new TypeError('Failed to fetch')
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(networkError))

    await expect(authApi.me()).rejects.toBe(networkError)
  })
})

describe('authApi.logout', () => {
  it('issues one POST to the API logout endpoint and resolves on 204', async () => {
    const fetchMock = stubFetch(() => new Response(null, { status: 204 }))

    await expect(authApi.logout()).resolves.toBeUndefined()

    expect(fetchMock).toHaveBeenCalledTimes(1)
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('http://localhost:5080/api/auth/logout')
    expect(init.method).toBe('POST')
  })

  it('rejects with an ApiError on a non-2xx response', async () => {
    stubFetch(() => jsonResponse(400, { title: 'Bad Request', status: 400 }, 'application/problem+json'))

    const error = await authApi.logout().catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 400 })
  })

  it('rejects with an ApiError of status 401 and no problem on a 401 with no body', async () => {
    stubFetch(() => new Response(null, { status: 401 }))

    const error = await authApi.logout().catch((err: unknown) => err)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 401, problem: null })
  })
})

describe('authApi.loginUrl', () => {
  it('returns the API login URL with the return URL encoded, without issuing a request', () => {
    const fetchMock = stubFetch(() => new Response(null, { status: 204 }))
    const returnUrl = 'http://localhost:5173/account?x=1'

    const result = authApi.loginUrl(returnUrl)

    expect(result).toBe(`http://localhost:5080/api/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`)
    expect(result).toBe('http://localhost:5080/api/auth/login?returnUrl=http%3A%2F%2Flocalhost%3A5173%2Faccount%3Fx%3D1')
    expect(fetchMock).toHaveBeenCalledTimes(0)
  })
})
