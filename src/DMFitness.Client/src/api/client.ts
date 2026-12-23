const BASE_URL = import.meta.env.VITE_API_BASE_URL

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

function requestHeaders(method: string, hasBody: boolean): Record<string, string> | undefined {
  const headers: Record<string, string> = {}
  // Anti-forgery: the API answers 400 to a non-GET request without X-Requested-With: XMLHttpRequest.
  if (method !== 'GET') headers['X-Requested-With'] = 'XMLHttpRequest'
  if (hasBody) headers['Content-Type'] = 'application/json'
  return Object.keys(headers).length === 0 ? undefined : headers
}

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  // 'include' sends the API's session cookie, which lives on the API's origin, not the SPA's.
  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    credentials: 'include',
    headers: requestHeaders(method, body !== undefined),
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (!response.ok) {
    const isProblem = response.headers.get('Content-Type')?.includes('application/problem+json')
    const problem = isProblem ? ((await response.json()) as ProblemDetails) : null
    throw new ApiError(response.status, problem)
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export const apiClient = {
  get: <T>(path: string) => request<T>('GET', path),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body),
  put: <T>(path: string, body?: unknown) => request<T>('PUT', path, body),
  patch: <T>(path: string, body?: unknown) => request<T>('PATCH', path, body),
  delete: <T>(path: string) => request<T>('DELETE', path),
}
