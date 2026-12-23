import { createRootRouteWithContext, createRoute, createRouter, Outlet } from '@tanstack/react-router'

import type { QueryClient } from '@tanstack/react-query'

import { queryClient } from './api/queryClient'
import { RequireAuth } from './auth/RequireAuth'
import { AppHeader } from './components/AppHeader'
import { AccountPage } from './pages/AccountPage'
import { ExerciseCreatePage } from './pages/ExerciseCreatePage'
import { ExerciseDetailPage } from './pages/ExerciseDetailPage'
import { ExerciseEditPage } from './pages/ExerciseEditPage'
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

function GuardedExerciseCreatePage() {
  return (
    <RequireAuth>
      <ExerciseCreatePage />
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

function GuardedExerciseEditPage() {
  const { exerciseId } = exerciseEditRoute.useParams()
  return (
    <RequireAuth>
      <ExerciseEditPage exerciseId={exerciseId} />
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

// The list's search, filters, source and page live in the URL (search, muscle, equipment, level,
// category, source, page), so a filtered list can be linked to and is restored on Back.
const exercisesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises',
  validateSearch: validateExercisesSearch,
  component: GuardedExercisesPage,
})

// A static segment outranks $exerciseId, so /exercises/new is the create form, never an id.
const exerciseCreateRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises/new',
  component: GuardedExerciseCreatePage,
})

const exerciseDetailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises/$exerciseId',
  component: GuardedExerciseDetailPage,
})

const exerciseEditRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exercises/$exerciseId/edit',
  component: GuardedExerciseEditPage,
})

// Exported so component tests can render the app's own routes in a memory history.
export const routeTree = rootRoute.addChildren([
  healthRoute,
  accountRoute,
  exercisesRoute,
  exerciseCreateRoute,
  exerciseDetailRoute,
  exerciseEditRoute,
])

export const router = createRouter({
  routeTree,
  context: { queryClient },
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
