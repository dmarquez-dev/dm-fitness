import { queryOptions } from '@tanstack/react-query'

import { healthApi } from './healthApi'

export const healthQueryOptions = () =>
  queryOptions({
    queryKey: ['health'],
    queryFn: () => healthApi.get(),
  })
