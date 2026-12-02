import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import type { CurrentUser } from '../types/auth'
import { authApi } from '../api/authApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { AuthProvider } from './AuthProvider'
import { navigateTo } from './browserNavigation'
import { useAuth } from './useAuth'

vi.mock('../api/authApi')
vi.mock('./browserNavigation')

const mockAuthApi = vi.mocked(authApi)

const ada: CurrentUser = { sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' }

interface AuthProbeProps {
  onSignOutError?: (err: unknown) => void
}

// Renders what useAuth() reports, and exposes signIn and signOut as buttons.
function AuthProbe({ onSignOutError }: AuthProbeProps) {
  const { status, user, signIn, signOut } = useAuth()

  return (
    <div>
      <p>status: {status}</p>
      <p>user: {user ? user.sub : 'none'}</p>
      <button type="button" onClick={() => signIn()}>
        Sign in
      </button>
      <button type="button" onClick={() => signOut().catch((err: unknown) => onSignOutError?.(err))}>
        Sign out
      </button>
    </div>
  )
}

function renderProbe(props: AuthProbeProps = {}) {
  return renderWithProviders(
    <AuthProvider>
      <AuthProbe {...props} />
    </AuthProvider>,
  )
}

describe('AuthProvider and useAuth', () => {
  it('settles to signedIn with the resolved user when me resolves a user', async () => {
    mockAuthApi.me.mockResolvedValue(ada)

    renderProbe()

    expect(await screen.findByText('status: signedIn')).toBeInTheDocument()
    expect(screen.getByText('user: user-1')).toBeInTheDocument()
  })

  it('settles to signedOut with no user when me resolves null (a 401)', async () => {
    mockAuthApi.me.mockResolvedValue(null)

    renderProbe()

    expect(await screen.findByText('status: signedOut')).toBeInTheDocument()
    expect(screen.getByText('user: none')).toBeInTheDocument()
  })

  it('reports loading while me is pending, then error with no user when me rejects', async () => {
    let rejectMe: (err: unknown) => void = () => {}
    mockAuthApi.me.mockReturnValue(
      new Promise<CurrentUser | null>((_resolve, reject) => {
        rejectMe = reject
      }),
    )

    renderProbe()

    expect(await screen.findByText('status: loading')).toBeInTheDocument()
    expect(screen.getByText('user: none')).toBeInTheDocument()

    rejectMe(new TypeError('Failed to fetch'))

    expect(await screen.findByText('status: error')).toBeInTheDocument()
    expect(screen.getByText('user: none')).toBeInTheDocument()
  })

  it('signIn navigates the browser once to the login URL for the current page', async () => {
    const user = userEvent.setup()
    mockAuthApi.me.mockResolvedValue(null)
    mockAuthApi.loginUrl.mockReturnValue('http://localhost:5080/api/auth/login?returnUrl=stubbed')

    renderProbe()
    await screen.findByText('status: signedOut')
    await user.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(mockAuthApi.loginUrl).toHaveBeenCalledWith(window.location.href)
    expect(navigateTo).toHaveBeenCalledTimes(1)
    expect(navigateTo).toHaveBeenCalledWith('http://localhost:5080/api/auth/login?returnUrl=stubbed')
  })

  it('signOut calls logout once and then reports signedOut with no user', async () => {
    const user = userEvent.setup()
    mockAuthApi.me.mockResolvedValue(ada)
    mockAuthApi.logout.mockResolvedValue(undefined)

    renderProbe()
    await screen.findByText('status: signedIn')
    await user.click(screen.getByRole('button', { name: 'Sign out' }))

    expect(await screen.findByText('status: signedOut')).toBeInTheDocument()
    expect(screen.getByText('user: none')).toBeInTheDocument()
    expect(mockAuthApi.logout).toHaveBeenCalledTimes(1)
  })

  it('signOut rejects with the logout error and leaves the user signed in when logout rejects', async () => {
    const user = userEvent.setup()
    const logoutError = new Error('logout failed')
    const handleSignOutError = vi.fn()
    mockAuthApi.me.mockResolvedValue(ada)
    mockAuthApi.logout.mockRejectedValue(logoutError)

    renderProbe({ onSignOutError: handleSignOutError })
    await screen.findByText('status: signedIn')
    await user.click(screen.getByRole('button', { name: 'Sign out' }))

    await waitFor(() => expect(handleSignOutError).toHaveBeenCalledWith(logoutError))
    expect(screen.getByText('status: signedIn')).toBeInTheDocument()
    expect(screen.getByText('user: user-1')).toBeInTheDocument()
  })
})
