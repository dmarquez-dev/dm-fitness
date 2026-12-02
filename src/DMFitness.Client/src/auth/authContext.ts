import { createContext } from 'react'

import type { CurrentUser } from '../types/auth'

import type { AuthStatus } from './useAuth'

export type AuthContextValue = {
  status: AuthStatus
  user: CurrentUser | null
  signIn: (returnUrl?: string) => void
  signOut: () => Promise<void>
}

// Internal to src/auth/: components read auth state only through useAuth.
export const AuthContext = createContext<AuthContextValue | null>(null)
