import type { CurrentUser } from '../types/auth'

import { ApiError, apiClient } from './client'

export const authApi = {
  // A 401 is the API's signed-out answer, not a failure, so it resolves to null.
  me: async (): Promise<CurrentUser | null> => {
    try {
      return await apiClient.get<CurrentUser>('/api/auth/me')
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) return null
      throw err
    }
  },

  logout: (): Promise<void> => apiClient.post<void>('/api/auth/logout'),

  // Sign-in is a full browser navigation to the API, never a request from the SPA.
  loginUrl: (returnUrl: string): string =>
    `${import.meta.env.VITE_API_BASE_URL}/api/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`,
}
