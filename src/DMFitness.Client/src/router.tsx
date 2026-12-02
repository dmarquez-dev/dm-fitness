import { createRootRouteWithContext, createRoute, createRouter, Outlet } from '@tanstack/react-router'

import type { QueryClient } from '@tanstack/react-query'

import { queryClient } from './api/queryClient'
import { RequireAuth } from './auth/RequireAuth'
import { AppHeader } from './components/AppHeader'
import { AccountPage } from './pages/AccountPage'
import { HealthPage } from './pages/HealthPage'

function RootLayout() {
  return (
    <>
      <AppHeader />
      <Outlet />
    </>
  )
}

function GuardedAccountPage() {
  return (
    <RequireAuth>
      <AccountPage />
    </RequireAuth>
  )
}

// Code-based route tree: no generated route file and no router Vite plugin.
const rootRoute = createRootRouteWithContext<{ queryClient: QueryClient }>()({
  component: RootLayout,
})

// Public: renders whether or not the user is signed in.
const healthRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: HealthPage,
})

const accountRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/account',
  component: GuardedAccountPage,
})

const routeTree = rootRoute.addChildren([healthRoute, accountRoute])

export const router = createRouter({
  routeTree,
  context: { queryClient },
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
