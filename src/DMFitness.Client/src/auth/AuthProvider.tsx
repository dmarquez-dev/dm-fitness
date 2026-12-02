import { type ReactNode, useCallback, useMemo } from 'react'

import { useQuery, useQueryClient } from '@tanstack/react-query'

import type { CurrentUser } from '../types/auth'
import { authApi } from '../api/authApi'
import { authMeQueryOptions } from '../api/authQueries'

import { AuthContext, type AuthContextValue } from './authContext'
import { navigateTo } from './browserNavigation'
import type { AuthStatus } from './useAuth'

interface AuthProviderProps {
  children: ReactNode
}

export function AuthProvider({ children }: AuthProviderProps) {
  const queryClient = useQueryClient()
  const { data, status: queryStatus } = useQuery(authMeQueryOptions())

  // me() resolves null on a 401, so a settled query is either a user or signed out.
  const status: AuthStatus =
    queryStatus === 'pending' ? 'loading' : queryStatus === 'error' ? 'error' : data ? 'signedIn' : 'signedOut'
  const user: CurrentUser | null = status === 'signedIn' ? (data ?? null) : null

  const signIn = useCallback((returnUrl?: string) => {
    navigateTo(authApi.loginUrl(returnUrl ?? window.location.href))
  }, [])

  const signOut = useCallback(async () => {
    await authApi.logout()
    queryClient.setQueryData(authMeQueryOptions().queryKey, null)
  }, [queryClient])

  const value = useMemo<AuthContextValue>(
    () => ({ status, user, signIn, signOut }),
    [status, user, signIn, signOut],
  )

  return <AuthContext value={value}>{children}</AuthContext>
}
