import type { Exercise, ExerciseListParams, ExercisePage } from '../types/exercise'

import { ApiError, apiClient } from './client'

// The order the API documents its query parameters in; the query string follows it, not the object's key order.
const LIST_PARAM_ORDER = ['search', 'muscle', 'equipment', 'level', 'category', 'page', 'pageSize'] as const

function listQuery(params: ExerciseListParams): string {
  const query = new URLSearchParams()
  for (const key of LIST_PARAM_ORDER) {
    const value = params[key]
    if (value === undefined) continue
    if (typeof value === 'string' && value.trim() === '') continue
    query.set(key, String(value))
  }
  const encoded = query.toString()
  return encoded === '' ? '' : `?${encoded}`
}

export const exerciseApi = {
  list: (params: ExerciseListParams): Promise<ExercisePage> =>
    apiClient.get<ExercisePage>(`/api/exercises${listQuery(params)}`),

  // A 404 means no exercise has that id, which the detail screen shows as not found, so it resolves to null.
  get: async (id: string): Promise<Exercise | null> => {
    try {
      return await apiClient.get<Exercise>(`/api/exercises/${encodeURIComponent(id)}`)
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) return null
      throw err
    }
  },
}
