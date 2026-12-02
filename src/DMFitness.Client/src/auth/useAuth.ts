import { useContext } from 'react'

import { AuthContext, type AuthContextValue } from './authContext'

export type AuthStatus = 'loading' | 'signedIn' | 'signedOut' | 'error'

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)
  if (value === null) throw new Error('useAuth must be used inside an AuthProvider')
  return value
}
