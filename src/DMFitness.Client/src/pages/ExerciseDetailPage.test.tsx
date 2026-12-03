import { screen, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

import type { Exercise } from '../types/exercise'
import { exerciseApi } from '../api/exerciseApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { ExerciseDetailPage } from './ExerciseDetailPage'

vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const curl: Exercise = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  force: 'pull',
  level: 'beginner',
  mechanic: 'isolation',
  equipment: 'barbell',
  primaryMuscles: ['biceps'],
  secondaryMuscles: ['forearms'],
  instructions: ['Stand up holding the bar.', 'Curl the weights forward.', 'Slowly lower the bar.'],
  category: 'strength',
}

function renderDetail(exerciseId = curl.id) {
  return renderWithProviders(<ExerciseDetailPage exerciseId={exerciseId} />, {
    initialEntries: [`/exercises/${exerciseId}`],
  })
}

describe('ExerciseDetailPage', () => {
  it('shows the name as the level-1 heading and the instructions in order', async () => {
    mockExerciseApi.get.mockResolvedValue(curl)

    renderDetail()

    expect(await screen.findByRole('heading', { level: 1, name: 'Barbell Curl' })).toBeInTheDocument()
    expect(mockExerciseApi.get).toHaveBeenCalledWith('Barbell_Curl')
    const instructions = screen.getByRole('list', { name: 'Instructions' })
    expect(instructions.tagName).toBe('OL')
    expect(within(instructions).getAllByRole('listitem').map((item) => item.textContent)).toEqual(curl.instructions)
    expect(screen.getByRole('list', { name: 'Primary muscles' })).toHaveTextContent('biceps')
    expect(screen.getByRole('list', { name: 'Secondary muscles' })).toHaveTextContent('forearms')
  })

  it('never shows the text null for missing force, mechanic and equipment', async () => {
    mockExerciseApi.get.mockResolvedValue({ ...curl, force: null, mechanic: null, equipment: null, secondaryMuscles: [] })

    renderDetail()

    const main = await screen.findByRole('main')
    await within(main).findByRole('heading', { level: 1, name: 'Barbell Curl' })
    expect(main).not.toHaveTextContent(/null/i)
    expect(within(main).queryByText('Force')).not.toBeInTheDocument()
    expect(within(main).queryByText('Mechanic')).not.toBeInTheDocument()
    expect(within(main).queryByText('Equipment')).not.toBeInTheDocument()
    expect(within(main).queryByRole('heading', { name: 'Secondary muscles' })).not.toBeInTheDocument()
  })

  it('shows Exercise not found and the back link when no exercise has the id', async () => {
    mockExerciseApi.get.mockResolvedValue(null)

    renderDetail('Nope')

    expect(await screen.findByRole('heading', { level: 1, name: 'Exercise not found' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to exercises' })).toHaveAttribute('href', '/exercises')
  })

  it('shows an alert when the exercise cannot be loaded', async () => {
    mockExerciseApi.get.mockRejectedValue(new TypeError('Failed to fetch'))

    renderDetail()

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not load this exercise')
  })

  it('shows a loading status while the exercise loads', async () => {
    mockExerciseApi.get.mockReturnValue(new Promise(() => {}))

    renderDetail()

    expect(await screen.findByRole('status')).toHaveTextContent('Loading exercise')
  })
})
