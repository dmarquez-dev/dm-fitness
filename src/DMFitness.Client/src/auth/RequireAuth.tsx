import { type ReactNode, useEffect, useRef } from 'react'

import { useAuth } from './useAuth'

interface RequireAuthProps {
  children: ReactNode
}

export function RequireAuth({ children }: RequireAuthProps) {
  const { status, signIn } = useAuth()
  // Guards against a second navigation when StrictMode re-runs the effect in development.
  const signInStarted = useRef(false)

  useEffect(() => {
    if (status !== 'signedOut' || signInStarted.current) return
    signInStarted.current = true
    signIn(window.location.href)
  }, [status, signIn])

  if (status === 'signedIn') return children

  if (status === 'error') {
    return (
      <p role="alert" className="mx-auto max-w-xl p-8 text-red-700">
        Could not check your sign-in. Reload the page to try again.
      </p>
    )
  }

  return (
    <p role="status" className="mx-auto max-w-xl p-8">
      {status === 'loading' ? 'Checking your sign-in...' : 'Redirecting to sign-in...'}
    </p>
  )
}
