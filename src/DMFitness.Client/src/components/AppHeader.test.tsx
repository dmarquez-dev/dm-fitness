import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import type { CurrentUser } from '../types/auth'
import { authApi } from '../api/authApi'
import { AuthProvider } from '../auth/AuthProvider'
import { navigateTo } from '../auth/browserNavigation'

import { renderWithProviders } from '../test/renderWithProviders'
import { AppHeader } from './AppHeader'

// me and logout are mocked; loginUrl stays real, so the sign-in URL is the one the browser would get.
vi.mock('../api/authApi', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../api/authApi')>()
  return { authApi: { ...actual.authApi, me: vi.fn(), logout: vi.fn() } }
})
vi.mock('../auth/browserNavigation')

const mockAuthApi = vi.mocked(authApi)

const ada: CurrentUser = { sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' }

function renderHeader(initialPath = '/') {
  return renderWithProviders(
    <AuthProvider>
      <AppHeader />
    </AuthProvider>,
    { initialEntries: [initialPath] },
  )
}

describe('AppHeader', () => {
  it('shows a Sign in button and no Sign out button when the user is signed out', async () => {
    mockAuthApi.me.mockResolvedValue(null)

    renderHeader()

    const banner = await screen.findByRole('banner')
    expect(await within(banner).findByRole('button', { name: 'Sign in' })).toBeInTheDocument()
    expect(within(banner).queryByRole('button', { name: 'Sign out' })).not.toBeInTheDocument()
  })

  it('shows the user name and a Sign out button and no Sign in button when the user is signed in', async () => {
    mockAuthApi.me.mockResolvedValue(ada)

    renderHeader()

    const banner = await screen.findByRole('banner')
    expect(await within(banner).findByRole('button', { name: 'Sign out' })).toBeInTheDocument()
    expect(within(banner).getByText('Ada Lovelace')).toBeInTheDocument()
    expect(within(banner).queryByRole('button', { name: 'Sign in' })).not.toBeInTheDocument()
  })

  it('shows the email as the display name when the user has no name', async () => {
    mockAuthApi.me.mockResolvedValue({ ...ada, name: null })

    renderHeader()

    const banner = await screen.findByRole('banner')
    expect(await within(banner).findByText('ada@example.com')).toBeInTheDocument()
  })

  it('shows neither button while the sign-in check is pending', async () => {
    mockAuthApi.me.mockReturnValue(new Promise(() => {}))

    renderHeader()

    const banner = await screen.findByRole('banner')
    expect(within(banner).queryByRole('button')).not.toBeInTheDocument()
  })

  it('shows the Sign in button when the sign-in check fails', async () => {
    mockAuthApi.me.mockRejectedValue(new TypeError('Failed to fetch'))

    renderHeader()

    const banner = await screen.findByRole('banner')
    expect(await within(banner).findByRole('button', { name: 'Sign in' })).toBeInTheDocument()
    expect(within(banner).queryByRole('button', { name: 'Sign out' })).not.toBeInTheDocument()
  })

  it('starts sign-in once with the login URL for the current URL when Sign in is clicked', async () => {
    const user = userEvent.setup()
    mockAuthApi.me.mockResolvedValue(null)

    renderHeader()
    await user.click(await screen.findByRole('button', { name: 'Sign in' }))

    expect(navigateTo).toHaveBeenCalledTimes(1)
    const loginUrl = new URL(vi.mocked(navigateTo).mock.calls[0][0])
    expect(loginUrl.pathname).toBe('/api/auth/login')
    expect(loginUrl.searchParams.get('returnUrl')).toBe(window.location.href)
  })

  it('signs out, then shows the Sign in button without starting a sign-in when Sign out is clicked', async () => {
    const user = userEvent.setup()
    mockAuthApi.me.mockResolvedValue(ada)
    mockAuthApi.logout.mockResolvedValue(undefined)

    renderHeader('/account')
    await user.click(await screen.findByRole('button', { name: 'Sign out' }))

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument()
    expect(mockAuthApi.logout).toHaveBeenCalledTimes(1)
    expect(screen.queryByText('Ada Lovelace')).not.toBeInTheDocument()
    expect(navigateTo).not.toHaveBeenCalled()
  })

  it('shows a Main navigation with an Exercises link to /exercises when the user is signed in', async () => {
    mockAuthApi.me.mockResolvedValue(ada)

    renderHeader()

    const banner = await screen.findByRole('banner')
    const nav = await within(banner).findByRole('navigation', { name: 'Main' })
    expect(within(nav).getByRole('link', { name: 'Exercises' })).toHaveAttribute('href', '/exercises')
  })

  it('shows exactly the Exercises link to /exercises then the Account link to /account in the Main navigation when signed in', async () => {
    mockAuthApi.me.mockResolvedValue(ada)

    renderHeader()

    const banner = await screen.findByRole('banner')
    const nav = await within(banner).findByRole('navigation', { name: 'Main' })
    const links = within(nav).getAllByRole('link')
    expect(links).toHaveLength(2)
    expect(links[0]).toHaveAccessibleName('Exercises')
    expect(links[0]).toHaveAttribute('href', '/exercises')
    expect(links[1]).toHaveAccessibleName('Account')
    expect(links[1]).toHaveAttribute('href', '/account')
  })

  it('shows no Account link when the user is signed out', async () => {
    mockAuthApi.me.mockResolvedValue(null)

    renderHeader()

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Account' })).not.toBeInTheDocument()
  })

  it('shows no Exercises link when the user is signed out', async () => {
    mockAuthApi.me.mockResolvedValue(null)

    renderHeader()

    expect(await screen.findByRole('button', { name: 'Sign in' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Exercises' })).not.toBeInTheDocument()
  })

  it('shows a sign-out alert and keeps the name and Sign out button when signing out fails', async () => {
    const user = userEvent.setup()
    mockAuthApi.me.mockResolvedValue(ada)
    mockAuthApi.logout.mockRejectedValue(new TypeError('Failed to fetch'))

    renderHeader()
    await user.click(await screen.findByRole('button', { name: 'Sign out' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not sign out')
    expect(screen.getByText('Ada Lovelace')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Sign out' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Sign in' })).not.toBeInTheDocument()
  })
})
