import type { Exercise, ExerciseInput, ExerciseListParams, ExercisePage } from '../types/exercise'

import { ApiError, apiClient } from './client'

// The order the API documents its query parameters in; the query string follows it, not the object's key order.
const LIST_PARAM_ORDER = [
  'search', 'muscle', 'equipment', 'level', 'category', 'source', 'page', 'pageSize',
] as const

const exercisePath = (id: string) => `/api/exercises/${encodeURIComponent(id)}`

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
      return await apiClient.get<Exercise>(exercisePath(id))
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) return null
      throw err
    }
  },

  create: (input: ExerciseInput): Promise<Exercise> => apiClient.post<Exercise>('/api/exercises', input),

  // Unlike get, a 404 rejects: the exercise the form is saving is gone, which the caller reports as an error.
  update: (id: string, input: ExerciseInput): Promise<Exercise> => apiClient.put<Exercise>(exercisePath(id), input),

  remove: (id: string): Promise<void> => apiClient.delete<void>(exercisePath(id)),
}
