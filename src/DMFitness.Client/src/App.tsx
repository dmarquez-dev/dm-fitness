import { RouterProvider } from '@tanstack/react-router'

import { QueryClientProvider } from '@tanstack/react-query'

import { queryClient } from './api/queryClient'
import { AuthProvider } from './auth/AuthProvider'

import { router } from './router'

// One AuthProvider above the router, so the header and the route guard share one ['auth', 'me'] query.
export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    </QueryClientProvider>
  )
}
