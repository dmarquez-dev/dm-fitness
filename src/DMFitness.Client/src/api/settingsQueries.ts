import { queryOptions } from '@tanstack/react-query'

import { settingsApi } from './settingsApi'

// A successful save writes the PUT's response into this query's data rather than invalidating it,
// so the saved unit shows without a refetch.
export const settingsQueryKey = ['settings'] as const

export const settingsQueryOptions = () =>
  queryOptions({
    queryKey: settingsQueryKey,
    queryFn: () => settingsApi.get(),
  })
