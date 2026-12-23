import {
  type AnyRoute,
  createMemoryHistory,
  createRootRouteWithContext,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import type { ReactNode } from 'react'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, type RenderOptions } from '@testing-library/react'

import { AuthProvider } from '../auth/AuthProvider'

interface Options extends RenderOptions {
  initialEntries?: string[]
  // Renders this route tree (the app's own, from router.tsx) under an AuthProvider instead of ui, so
  // a test can follow links from page to page. The test mocks authApi to sign the user in.
  routeTree?: AnyRoute
}

export function renderWithProviders(ui: ReactNode, { initialEntries = ['/'], routeTree, ...options }: Options = {}) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })

  // Without a routeTree, the root route renders the component under test; the index and splat
  // routes only make any initial path match.
  const rootRoute = createRootRouteWithContext<{ queryClient: QueryClient }>()({
    component: () => ui,
  })
  const singleComponentTree = rootRoute.addChildren([
    createRoute({ getParentRoute: () => rootRoute, path: '/' }),
    createRoute({ getParentRoute: () => rootRoute, path: '$' }),
  ])

  const router = createRouter({
    routeTree: routeTree ?? singleComponentTree,
    history: createMemoryHistory({ initialEntries }),
    context: { queryClient },
  })

  const routed = <RouterProvider router={router} />

  const result = render(
    <QueryClientProvider client={queryClient}>
      {routeTree === undefined ? routed : <AuthProvider>{routed}</AuthProvider>}
    </QueryClientProvider>,
    options,
  )
  // The router is returned so a test can read the location a navigation reached.
  return { ...result, router }
}
