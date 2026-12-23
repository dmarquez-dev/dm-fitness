import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import type { UserSettings } from '../types/settings'
import { authApi } from '../api/authApi'
import { ApiError } from '../api/client'
import { settingsApi } from '../api/settingsApi'
import { AuthProvider } from '../auth/AuthProvider'
import { RequireAuth } from '../auth/RequireAuth'

import { renderWithProviders } from '../test/renderWithProviders'
import { AccountPage } from './AccountPage'

vi.mock('../api/authApi')
vi.mock('../api/settingsApi')
vi.mock('../auth/browserNavigation')

const mockAuthApi = vi.mocked(authApi)
const mockSettingsApi = vi.mocked(settingsApi)

const kilograms = 'Kilograms (kg)'
const pounds = 'Pounds (lb)'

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

function signIn() {
  mockAuthApi.me.mockResolvedValue({ sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' })
}

// Renders the page signed in with the given saved settings, and waits for the Weight unit group.
async function renderWithSavedUnit(saved: UserSettings) {
  signIn()
  mockSettingsApi.get.mockResolvedValue(saved)
  renderAccountPage()
  const main = await screen.findByRole('main')
  await within(main).findByRole('group', { name: 'Weight unit' })
  return main
}

function radio(name: string) {
  return screen.getByRole('radio', { name })
}

// A promise the test settles itself, so it can look at the page while the save is in flight.
function deferred<T>() {
  let resolve!: (value: T) => void
  const promise = new Promise<T>((res) => {
    resolve = res
  })
  return { promise, resolve }
}

describe('AccountPage', () => {
  it('shows the Account heading and the user name and email under their labels when signed in', async () => {
    mockAuthApi.me.mockResolvedValue({ sub: 'user-1', name: 'Ada Lovelace', email: 'ada@example.com' })
    mockSettingsApi.get.mockResolvedValue({ weightUnit: 'kg' })

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(within(main).getByRole('heading', { level: 1, name: 'Account' })).toBeInTheDocument()
    expect(definitionsByTerm(main)).toEqual({ Name: 'Ada Lovelace', Email: 'ada@example.com' })
  })

  it('shows Not provided for the name and the email when both are null', async () => {
    mockAuthApi.me.mockResolvedValue({ sub: 'user-1', name: null, email: null })
    mockSettingsApi.get.mockResolvedValue({ weightUnit: 'kg' })

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(definitionsByTerm(main)).toEqual({ Name: 'Not provided', Email: 'Not provided' })
  })
})

describe('AccountPage Weight unit', () => {
  it('shows exactly the Kilograms then Pounds radios with Kilograms checked when the saved unit is kg', async () => {
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    const group = within(main).getByRole('group', { name: 'Weight unit' })
    const radios = within(group).getAllByRole('radio')
    expect(radios).toHaveLength(2)
    expect(radios[0]).toHaveAccessibleName(kilograms)
    expect(radios[1]).toHaveAccessibleName(pounds)
    expect(radios[0]).toBeChecked()
    expect(radios[1]).not.toBeChecked()
  })

  it('shows Pounds checked and Kilograms unchecked when the saved unit is lb', async () => {
    await renderWithSavedUnit({ weightUnit: 'lb' })

    expect(radio(pounds)).toBeChecked()
    expect(radio(kilograms)).not.toBeChecked()
  })

  it('saves exactly { weightUnit: lb } once when Pounds is chosen with kg saved', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockResolvedValue({ weightUnit: 'lb' })
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    await within(main).findByText('Weight unit saved.')
    expect(mockSettingsApi.update.mock.calls).toStrictEqual([[{ weightUnit: 'lb' }]])
  })

  it('shows Pounds checked after the save settles because the PUT response becomes the settings data', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockResolvedValue({ weightUnit: 'lb' })
    // The GET keeps answering kg, so only the PUT's response can make Pounds checked.
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    await within(main).findByText('Weight unit saved.')
    expect(radio(pounds)).toBeChecked()
    expect(radio(kilograms)).not.toBeChecked()
  })

  it('shows the status Weight unit saved. after a save succeeds', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockResolvedValue({ weightUnit: 'lb' })
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    await within(main).findByText('Weight unit saved.')
    expect(within(main).getByRole('status')).toHaveTextContent(/^Weight unit saved\.$/)
  })

  it('shows the save failure alert when the save fails', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockRejectedValue(new ApiError(500, null))
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    expect(await within(main).findByRole('alert')).toHaveTextContent(
      /^Could not save your weight unit\. Try again later\.$/,
    )
  })

  it('shows the saved unit Kilograms checked again after the save fails', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockRejectedValue(new ApiError(500, null))
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    await within(main).findByRole('alert')
    expect(radio(kilograms)).toBeChecked()
    expect(radio(pounds)).not.toBeChecked()
  })

  it('removes the failure alert when the next save starts', async () => {
    const user = userEvent.setup()
    mockSettingsApi.update.mockRejectedValueOnce(new ApiError(500, null))
    const retry = deferred<UserSettings>()
    mockSettingsApi.update.mockReturnValueOnce(retry.promise)
    const main = await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))
    await within(main).findByRole('alert')
    await user.click(radio(pounds))

    expect(within(main).queryByRole('alert')).not.toBeInTheDocument()
    expect(mockSettingsApi.update).toHaveBeenCalledTimes(2)
  })

  it('shows the chosen unit Pounds checked while the save is in flight', async () => {
    const user = userEvent.setup()
    const pending = deferred<UserSettings>()
    mockSettingsApi.update.mockReturnValue(pending.promise)
    await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))

    expect(radio(pounds)).toBeChecked()
    expect(radio(kilograms)).not.toBeChecked()
  })

  it('sends no second save when Kilograms is chosen while the Pounds save is in flight', async () => {
    const user = userEvent.setup()
    const pending = deferred<UserSettings>()
    mockSettingsApi.update.mockReturnValue(pending.promise)
    await renderWithSavedUnit({ weightUnit: 'kg' })

    await user.click(radio(pounds))
    await user.click(radio(kilograms))

    expect(mockSettingsApi.update).toHaveBeenCalledTimes(1)
  })

  it('shows the status Loading settings... and no radio while the settings are loading', async () => {
    signIn()
    mockSettingsApi.get.mockReturnValue(new Promise(() => {}))

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(within(main).getByRole('status')).toHaveTextContent(/^Loading settings\.\.\.$/)
    expect(within(main).queryByRole('radio')).not.toBeInTheDocument()
  })

  it('shows the load failure alert and no radio when the settings fail to load', async () => {
    signIn()
    mockSettingsApi.get.mockRejectedValue(new ApiError(500, null))

    renderAccountPage()

    const main = await screen.findByRole('main')
    expect(await within(main).findByRole('alert')).toHaveTextContent(
      /^Could not load your settings\. Try again later\.$/,
    )
    expect(within(main).queryByRole('radio')).not.toBeInTheDocument()
  })
})
