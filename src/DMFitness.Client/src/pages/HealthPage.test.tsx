import { screen, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

import { healthApi } from '../api/healthApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { HealthPage } from './HealthPage'

vi.mock('../api/healthApi')

const mockHealthApi = vi.mocked(healthApi)

describe('HealthPage', () => {
  it('shows the response status verbatim inside the API health landmark when the call succeeds', async () => {
    mockHealthApi.get.mockResolvedValue({ status: 'Degraded', checks: [] })

    renderWithProviders(<HealthPage />)

    const main = await screen.findByRole('main')
    expect(within(main).getByRole('heading', { level: 1, name: 'API health' })).toBeInTheDocument()
    expect(await within(main).findByRole('status')).toHaveTextContent(/^Degraded$/)
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows the API error alert and no status when the call fails', async () => {
    mockHealthApi.get.mockRejectedValue(new TypeError('Failed to fetch'))

    renderWithProviders(<HealthPage />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not reach the API')
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  it('shows the checking message while the call is pending', async () => {
    mockHealthApi.get.mockReturnValue(new Promise(() => {}))

    renderWithProviders(<HealthPage />)

    expect(await screen.findByRole('status')).toHaveTextContent(/^Checking API health\.\.\.$/)
  })
})
