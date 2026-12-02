import { queryOptions } from '@tanstack/react-query'

import { authApi } from './authApi'

export const authMeQueryOptions = () =>
  queryOptions({
    queryKey: ['auth', 'me'],
    queryFn: () => authApi.me(),
  })
