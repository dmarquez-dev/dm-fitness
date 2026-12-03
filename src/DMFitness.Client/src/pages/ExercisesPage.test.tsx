import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import type { ExercisePage, ExerciseSummary } from '../types/exercise'
import { exerciseApi } from '../api/exerciseApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { ExercisesPage } from './ExercisesPage'

vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const curl: ExerciseSummary = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  level: 'beginner',
  category: 'strength',
  equipment: 'barbell',
  primaryMuscles: ['biceps'],
}

const squat: ExerciseSummary = {
  id: 'Barbell_Full_Squat',
  name: 'Barbell Full Squat',
  level: 'intermediate',
  category: 'strength',
  equipment: 'barbell',
  primaryMuscles: ['quadriceps'],
}

function pageOf(items: ExerciseSummary[], totalCount = items.length, page = 1): ExercisePage {
  return { items, page, pageSize: 20, totalCount }
}

function renderCatalog(initialPath = '/exercises') {
  return renderWithProviders(<ExercisesPage />, { initialEntries: [initialPath] })
}

describe('ExercisesPage', () => {
  beforeEach(() => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl, squat]))
  })

  it('shows a loading status while the first page loads', async () => {
    mockExerciseApi.list.mockReturnValue(new Promise(() => {}))

    renderCatalog()

    expect(await screen.findByRole('status')).toHaveTextContent('Loading exercises')
  })

  it('shows an alert when the list cannot be loaded', async () => {
    mockExerciseApi.list.mockRejectedValue(new TypeError('Failed to fetch'))

    renderCatalog()

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not load exercises')
  })

  it('shows the empty state and keeps the search box and the four selects when nothing matches', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([], 0))

    renderCatalog()

    expect(await screen.findByText(/No exercises match/)).toBeInTheDocument()
    expect(screen.getByRole('searchbox', { name: 'Search exercises' })).toBeInTheDocument()
    for (const name of ['Muscle', 'Equipment', 'Level', 'Category']) {
      expect(screen.getByRole('combobox', { name })).toBeInTheDocument()
    }
  })

  it('lists one link per exercise to its detail page and states the total', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl, squat], 2))

    renderCatalog()

    const main = await screen.findByRole('main')
    await within(main).findByRole('link', { name: 'Barbell Curl' })
    expect(within(main).getByRole('status')).toHaveTextContent(/^2 exercises$/)
    const list = within(main).getByRole('list')
    const items = within(list).getAllByRole('listitem')
    expect(items).toHaveLength(2)
    expect(within(items[0]).getByRole('link', { name: 'Barbell Curl' })).toHaveAttribute(
      'href',
      '/exercises/Barbell_Curl',
    )
    expect(within(items[1]).getByRole('link', { name: 'Barbell Full Squat' })).toHaveAttribute(
      'href',
      '/exercises/Barbell_Full_Squat',
    )
  })

  it('states a single result in the singular', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl], 1))

    renderCatalog()

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('status')).toHaveTextContent(/^1 exercise$/)
  })

  it('sends no request while typing and searches page 1 with the text when Enter is pressed', async () => {
    const user = userEvent.setup()
    mockExerciseApi.list.mockResolvedValue(pageOf([curl], 45, 2))

    renderCatalog('/exercises?page=2')
    await screen.findByRole('link', { name: 'Barbell Curl' })
    const callsBefore = mockExerciseApi.list.mock.calls.length

    await user.type(screen.getByRole('searchbox', { name: 'Search exercises' }), 'curl')
    expect(mockExerciseApi.list).toHaveBeenCalledTimes(callsBefore)

    await user.keyboard('{Enter}')
    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ search: 'curl', page: 1 })),
    )
  })

  it('filters by muscle on page 1 when a muscle is selected', async () => {
    const user = userEvent.setup()
    mockExerciseApi.list.mockResolvedValue(pageOf([squat], 45, 2))

    renderCatalog('/exercises?page=2')
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Muscle' }), 'quadriceps')

    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(
        expect.objectContaining({ muscle: 'quadriceps', page: 1 }),
      ),
    )
  })

  it('filters by equipment when equipment is selected', async () => {
    const user = userEvent.setup()

    renderCatalog()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Equipment' }), 'barbell')

    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ equipment: 'barbell' })),
    )
  })

  it('filters by level when a level is selected', async () => {
    const user = userEvent.setup()

    renderCatalog()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Level' }), 'expert')

    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ level: 'expert' })),
    )
  })

  it('filters by category when a category is selected', async () => {
    const user = userEvent.setup()

    renderCatalog()
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Category' }), 'cardio')

    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ category: 'cardio' })),
    )
  })

  it('requests page 2 when Next page is activated', async () => {
    const user = userEvent.setup()
    mockExerciseApi.list.mockResolvedValue(pageOf([curl, squat], 45))

    renderCatalog()
    await screen.findByRole('link', { name: 'Barbell Curl' })
    await user.click(screen.getByRole('button', { name: 'Next page' }))

    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 })),
    )
  })

  it('disables Previous page on the first page', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl, squat], 45))

    renderCatalog()
    await screen.findByRole('link', { name: 'Barbell Curl' })

    expect(screen.getByRole('button', { name: 'Previous page' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Next page' })).toBeEnabled()
  })

  it('disables Next page on the last page', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl], 45, 3))

    renderCatalog('/exercises?page=3')
    await screen.findByRole('link', { name: 'Barbell Curl' })

    expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 3 }))
    expect(screen.getByRole('button', { name: 'Next page' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Previous page' })).toBeEnabled()
  })

  it('labels the search box and the four selects, each select starting with Any', async () => {
    renderCatalog()

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByLabelText('Search exercises')).toHaveAttribute('type', 'search')
    expect(screen.getByRole('button', { name: 'Search' })).toBeInTheDocument()
    for (const name of ['Muscle', 'Equipment', 'Level', 'Category']) {
      const select = screen.getByLabelText(name)
      expect(select).toBe(screen.getByRole('combobox', { name }))
      const first = within(select).getAllByRole('option')[0]
      expect(first).toHaveTextContent('Any')
      expect(first).toHaveValue('')
    }
  })

  it('shows the filters and search held in the URL', async () => {
    renderCatalog('/exercises?search=curl&level=beginner')

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('searchbox', { name: 'Search exercises' })).toHaveValue('curl')
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveValue('beginner')
    expect(mockExerciseApi.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ search: 'curl', level: 'beginner', page: 1 }),
    )
  })
})
