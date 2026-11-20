import { createRootRouteWithContext, createRoute, createRouter, Outlet } from '@tanstack/react-router'

import type { QueryClient } from '@tanstack/react-query'

import { queryClient } from './api/queryClient'
import { HealthPage } from './pages/HealthPage'

// Code-based route tree: no generated route file and no router Vite plugin.
const rootRoute = createRootRouteWithContext<{ queryClient: QueryClient }>()({
  component: Outlet,
})

const healthRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: HealthPage,
})

const routeTree = rootRoute.addChildren([healthRoute])

export const router = createRouter({
  routeTree,
  context: { queryClient },
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
