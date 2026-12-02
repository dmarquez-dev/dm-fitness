import { screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'

import type { CurrentUser } from '../types/auth'
import { authApi } from '../api/authApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { AuthProvider } from './AuthProvider'
import { navigateTo } from './browserNavigation'
import { RequireAuth } from './RequireAuth'

// me and logout are mocked; loginUrl stays real, so the redirect URL is the one the browser would get.
vi.mock('../api/authApi', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/authApi')>()
  return { authApi: { ...actual.authApi, me: vi.fn(), logout: vi.fn() } }
})
vi.mock('./browserNavigation')

const mockAuthApi = vi.mocked(authApi)

function renderGuarded(initialPath = '/') {
  return renderWithProviders(
    <AuthProvider>
      <RequireAuth>
        <p>Protected content</p>
      </RequireAuth>
    </AuthProvider>,
    { initialEntries: [initialPath] },
  )
}

afterEach(() => {
  window.history.replaceState(null, '', '/')
})

describe('RequireAuth', () => {
  it('shows the redirect message and starts sign-in once with the current URL when signed out', async () => {
    window.history.replaceState(null, '', '/account')
    mockAuthApi.me.mockResolvedValue(null)

    renderGuarded('/account')

    expect(await screen.findByText('Redirecting to sign-in...')).toBeInTheDocument()
    await waitFor(() => expect(navigateTo).toHaveBeenCalledTimes(1))
    const loginUrl = new URL(vi.mocked(navigateTo).mock.calls[0][0])
    expect(loginUrl.pathname).toBe('/api/auth/login')
    expect(new URL(loginUrl.searchParams.get('returnUrl') ?? '').pathname).toBe('/account')
    expect(screen.queryByText('Protected content')).not.toBeInTheDocument()
  })

  it('renders its children and never starts sign-in when signed in', async () => {
    let resolveMe: (user: CurrentUser) => void = () => {}
    mockAuthApi.me.mockReturnValue(
      new Promise<CurrentUser | null>((resolve) => {
        resolveMe = resolve
      }),
    )

    renderGuarded()
    // The children must not appear before the check settles.
    expect(await screen.findByText('Checking your sign-in...')).toBeInTheDocument()
    expect(screen.queryByText('Protected content')).not.toBeInTheDocument()

    resolveMe({ sub: 'user-1', name: 'Ada Lovelace', email: null })

    expect(await screen.findByText('Protected content')).toBeInTheDocument()
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
    expect(navigateTo).not.toHaveBeenCalled()
  })

  it('shows the checking message and starts no sign-in while the check is pending', async () => {
    mockAuthApi.me.mockReturnValue(new Promise(() => {}))

    renderGuarded()

    expect(await screen.findByText('Checking your sign-in...')).toBeInTheDocument()
    expect(screen.queryByText('Protected content')).not.toBeInTheDocument()
    expect(navigateTo).not.toHaveBeenCalled()
  })

  it('shows an alert and starts no sign-in when the check fails', async () => {
    mockAuthApi.me.mockRejectedValue(new TypeError('Failed to fetch'))

    renderGuarded()

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not check your sign-in')
    expect(screen.queryByText('Protected content')).not.toBeInTheDocument()
    expect(navigateTo).not.toHaveBeenCalled()
  })
})
