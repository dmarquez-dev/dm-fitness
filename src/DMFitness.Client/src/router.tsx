import { createRootRouteWithContext, createRoute, createRouter, Outlet } from '@tanstack/react-router'

import type { QueryClient } from '@tanstack/react-query'

import { queryClient } from './api/queryClient'
import { RequireAuth } from './auth/RequireAuth'
import { AppHeader } from './components/AppHeader'
import { AccountPage } from './pages/AccountPage'
import { ExerciseDetailPage } from './pages/ExerciseDetailPage'
import { ExercisesPage, validateExercisesSearch } from './pages/ExercisesPage'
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

function GuardedExercisesPage() {
  return (
    <RequireAuth>
      <ExercisesPage />
    </RequireAuth>
  )
}

function GuardedExerciseDetailPage() {
  const { exerciseId } = exerciseDetailRoute.useParams()
  return (
    <RequireAuth>
      <ExerciseDetailPage exerciseId={exerciseId} />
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

// The catalog's search, filters and page live in the URL (search, muscle, equipment, level, category,
// page), so a filtered list can be linked to and is restored on Back.
const exercisesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises',
  validateSearch: validateExercisesSearch,
  component: GuardedExercisesPage,
})

const exerciseDetailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises/$exerciseId',
  component: GuardedExerciseDetailPage,
})

const routeTree = rootRoute.addChildren([healthRoute, accountRoute, exercisesRoute, exerciseDetailRoute])

export const router = createRouter({
  routeTree,
  context: { queryClient },
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
