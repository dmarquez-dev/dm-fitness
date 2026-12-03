import { queryOptions } from '@tanstack/react-query'

import type { ExerciseListParams } from '../types/exercise'

import { exerciseApi } from './exerciseApi'

// Keys are typed as tuples so consumers see ['exercises', 'list', params] rather than a widened array.
type ExerciseListQueryKey = ['exercises', 'list', ExerciseListParams]
type ExerciseQueryKey = ['exercises', string]

export const exerciseListQueryOptions = (params: ExerciseListParams) => {
  const queryKey: ExerciseListQueryKey = ['exercises', 'list', params]
  return queryOptions({
    queryKey,
    queryFn: () => exerciseApi.list(params),
  })
}

export const exerciseQueryOptions = (id: string) => {
  const queryKey: ExerciseQueryKey = ['exercises', id]
  return queryOptions({
    queryKey,
    queryFn: () => exerciseApi.get(id),
  })
}
