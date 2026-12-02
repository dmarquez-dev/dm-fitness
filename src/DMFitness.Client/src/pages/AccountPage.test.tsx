import { screen, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

import { authApi } from '../api/authApi'
import { AuthProvider } from '../auth/AuthProvider'
import { RequireAuth } from '../auth/RequireAuth'

import { renderWithProviders } from '../test/renderWithProviders'
import { AccountPage } from './AccountPage'

vi.mock('../api/authApi')
vi.mock('../auth/browserNavigation')

const mockAuthApi = vi.mocked(authApi)

// Rendered as the router renders it: behind the guard, inside the provider.
function renderAccountPage() {
  return renderWithProviders(
    <AuthProvider>
      <RequireAuth>
        <AccountPage />
      </RequireAuth>
    </AuthProvider>,
    { initialEntries: ['/account'] },
  )
}

// Pairs each term (dt) with the definition (dd) that follows it.
function definitionsByTerm(main: HTMLElement): Record<string, string> {
  const terms = within(main).getAllByRole('term')
  const definitions = within(main).getAllByRole('definition')
  return Object.fromEntries(terms.map((term, i) => [term.textContent ?? '', definitions[i]?.textContent ?? '']))
}

describe('AccountPage', () => {
  it('shows the Account heading and the user name and email under their labels when signed in', async () => {
    mockAuthApi.me.mockResolvedValue({ sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' })

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(within(main).getByRole('heading', { level: 1, name: 'Account' })).toBeInTheDocument()
    expect(definitionsByTerm(main)).toEqual({ Name: 'Ada Lovelace', Email: 'ada@example.com' })
  })

  it('shows Not provided for the name and the email when both are null', async () => {
    mockAuthApi.me.mockResolvedValue({ sub: 'user-1', name: null, email: null })

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(definitionsByTerm(main)).toEqual({ Name: 'Not provided', Email: 'Not provided' })
  })
})
