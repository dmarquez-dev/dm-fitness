import { Link, useNavigate } from '@tanstack/react-router'
import { useState } from 'react'

import type { CurrentUser } from '../types/auth'
import { useAuth } from '../auth/useAuth'

const buttonClassName =
  'min-h-6 min-w-6 shrink-0 rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-900 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

const navLinkClassName =
  'text-sm font-medium text-blue-800 underline hover:text-blue-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

function displayName(user: CurrentUser): string {
  return user.name ?? user.email ?? user.sub
}

export function AppHeader() {
  const { status, user, signIn, signOut } = useAuth()
  const navigate = useNavigate()
  const [signOutFailed, setSignOutFailed] = useState(false)

  async function handleSignOut() {
    setSignOutFailed(false)
    // Leave any guarded route first, so its guard does not start a sign-in once the user is cleared.
    await navigate({ to: '/' })
    try {
      await signOut()
    } catch {
      setSignOutFailed(true)
    }
  }

  return (
    <header className="border-b border-slate-200 bg-white">
      <div className="mx-auto flex max-w-xl flex-wrap items-center justify-between gap-x-4 gap-y-2 px-4 py-3">
        <p className="text-base font-semibold">DM Fitness</p>
        {status === 'signedIn' ? (
          <nav aria-label="Main" className="flex flex-wrap gap-x-4 gap-y-2">
            <Link to="/exercises" className={navLinkClassName}>
              Exercises
            </Link>
            <Link to="/account" className={navLinkClassName}>
              Account
            </Link>
          </nav>
        ) : null}
        {status === 'signedIn' && user ? (
          <div className="flex min-w-0 items-center gap-3">
            <p className="min-w-0 text-sm wrap-anywhere">{displayName(user)}</p>
            <button type="button" className={buttonClassName} onClick={() => void handleSignOut()}>
              Sign out
            </button>
          </div>
        ) : status === 'signedOut' || status === 'error' ? (
          <button type="button" className={buttonClassName} onClick={() => signIn()}>
            Sign in
          </button>
        ) : null}
      </div>
      {signOutFailed && status === 'signedIn' ? (
        <p role="alert" className="mx-auto max-w-xl px-4 pb-3 text-sm text-red-700">
          Could not sign out. Try again.
        </p>
      ) : null}
    </header>
  )
}
