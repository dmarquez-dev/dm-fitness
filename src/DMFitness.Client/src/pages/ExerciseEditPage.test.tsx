import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import type { Exercise } from '../types/exercise'
import { authApi } from '../api/authApi'
import { ApiError } from '../api/client'
import { exerciseApi } from '../api/exerciseApi'

import { routeTree } from '../router'
import { renderWithProviders } from '../test/renderWithProviders'
import { ExerciseEditPage } from './ExerciseEditPage'

vi.mock('../api/authApi')
vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const myPress: Exercise = {
  id: '6f1c2a9e-1d2b-4c3a-9e8f-0a1b2c3d4e5f',
  name: 'My Band Press',
  force: 'push',
  level: 'intermediate',
  mechanic: 'compound',
  equipment: 'bands',
  primaryMuscles: ['chest', 'triceps'],
  secondaryMuscles: ['shoulders'],
  instructions: ['Anchor the band behind you.', 'Press forward.'],
  category: 'strength',
  isCustom: true,
}

const curl: Exercise = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  force: 'pull',
  level: 'beginner',
  mechanic: 'isolation',
  equipment: 'barbell',
  primaryMuscles: ['biceps'],
  secondaryMuscles: ['forearms'],
  instructions: ['Stand up holding the bar.'],
  category: 'strength',
  isCustom: false,
}

function renderEdit(exerciseId = myPress.id) {
  return renderWithProviders(<ExerciseEditPage exerciseId={exerciseId} />, {
    initialEntries: [`/exercises/${exerciseId}/edit`],
  })
}

function checkedMuscles(groupName: string): string[] {
  return within(screen.getByRole('group', { name: groupName }))
    .getAllByRole('checkbox')
    .filter((box) => (box as HTMLInputElement).checked)
    .map((box) => (box as HTMLInputElement).value)
}

describe('ExerciseEditPage', () => {
  it('opens from the detail page filled with the exercise, saves the full input and shows the detail page', async () => {
    const user = userEvent.setup()
    vi.mocked(authApi.me).mockResolvedValue({ sub: 'user-1', name: 'Ada Lovelace', email: null })
    mockExerciseApi.get.mockResolvedValue(myPress)
    mockExerciseApi.update.mockResolvedValue({ ...myPress, name: 'Band Press' })

    const { router } = renderWithProviders(null, { routeTree, initialEntries: [`/exercises/${myPress.id}`] })
    await user.click(await screen.findByRole('link', { name: 'Edit' }))
    expect(await screen.findByRole('heading', { level: 1, name: 'Edit exercise' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(`/exercises/${myPress.id}/edit`)

    const name = screen.getByRole('textbox', { name: 'Name' })
    expect(name).toHaveValue('My Band Press')
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveValue('intermediate')
    expect(screen.getByRole('combobox', { name: 'Category' })).toHaveValue('strength')
    expect(screen.getByRole('combobox', { name: 'Force' })).toHaveValue('push')
    expect(screen.getByRole('combobox', { name: 'Mechanic' })).toHaveValue('compound')
    expect(screen.getByRole('combobox', { name: 'Equipment' })).toHaveValue('bands')
    expect(checkedMuscles('Primary muscles')).toEqual(['chest', 'triceps'])
    expect(checkedMuscles('Secondary muscles')).toEqual(['shoulders'])
    expect(screen.getByRole('textbox', { name: 'Instructions' })).toHaveValue(
      'Anchor the band behind you.\nPress forward.',
    )

    await user.clear(name)
    await user.type(name, 'Band Press')
    await user.click(screen.getByRole('button', { name: 'Save changes' }))

    await waitFor(() => expect(router.state.location.pathname).toBe(`/exercises/${myPress.id}`))
    expect(mockExerciseApi.update).toHaveBeenCalledTimes(1)
    expect(mockExerciseApi.update).toHaveBeenCalledWith(myPress.id, {
      name: 'Band Press',
      force: 'push',
      level: 'intermediate',
      mechanic: 'compound',
      equipment: 'bands',
      primaryMuscles: ['chest', 'triceps'],
      secondaryMuscles: ['shoulders'],
      instructions: ['Anchor the band behind you.', 'Press forward.'],
      category: 'strength',
    })
  })

  it('fills None for missing optional fields and links Cancel back to the detail page', async () => {
    mockExerciseApi.get.mockResolvedValue({ ...myPress, force: null, mechanic: null, equipment: null })

    renderEdit()

    await screen.findByRole('heading', { level: 1, name: 'Edit exercise' })
    for (const name of ['Force', 'Mechanic', 'Equipment']) {
      const select = screen.getByRole('combobox', { name })
      expect(select).toHaveValue('')
      expect(within(select).getByRole('option', { name: 'None', selected: true })).toBeInTheDocument()
    }
    expect(screen.getByRole('link', { name: 'Cancel' })).toHaveAttribute('href', `/exercises/${myPress.id}`)
  })

  it('shows Exercise not found and no form for a catalog exercise', async () => {
    mockExerciseApi.get.mockResolvedValue(curl)

    renderEdit(curl.id)

    expect(await screen.findByRole('heading', { level: 1, name: 'Exercise not found' })).toBeInTheDocument()
    expect(screen.queryByRole('textbox', { name: 'Name' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save changes' })).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Edit exercise' })).not.toBeInTheDocument()
  })

  it('shows Exercise not found and no form for an id the API answers 404 for', async () => {
    // exerciseApi.get resolves null on a 404.
    mockExerciseApi.get.mockResolvedValue(null)

    renderEdit('Nope')

    expect(await screen.findByRole('heading', { level: 1, name: 'Exercise not found' })).toBeInTheDocument()
    expect(mockExerciseApi.get).toHaveBeenCalledWith('Nope')
    expect(screen.queryByRole('textbox', { name: 'Name' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save changes' })).not.toBeInTheDocument()
  })

  it('shows an alert and no form when the exercise cannot be loaded', async () => {
    mockExerciseApi.get.mockRejectedValue(new TypeError('Failed to fetch'))

    renderEdit()

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not load this exercise')
    expect(screen.queryByRole('textbox', { name: 'Name' })).not.toBeInTheDocument()
  })

  it('shows This exercise no longer exists above Save changes when the update answers 404', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)
    mockExerciseApi.update.mockRejectedValue(new ApiError(404, { status: 404, title: 'Not Found' }))

    renderEdit()
    await user.click(await screen.findByRole('button', { name: 'Save changes' }))

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent(/^This exercise no longer exists\.$/)
    const submit = screen.getByRole('button', { name: 'Save changes' })
    expect(alert.compareDocumentPosition(submit) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(mockExerciseApi.update).toHaveBeenCalledWith(myPress.id, expect.objectContaining({ name: 'My Band Press' }))
    expect(screen.getByRole('textbox', { name: 'Name' })).toHaveValue('My Band Press')
  })
})
