import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { EXERCISE_MUSCLES, type ExercisePage, type ExerciseSummary } from '../types/exercise'
import { exerciseApi } from '../api/exerciseApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { ExercisesPage } from './ExercisesPage'

vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const curl: ExerciseSummary = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  primaryMuscles: ['biceps'],
  isCustom: false,
}

const squat: ExerciseSummary = {
  id: 'Barbell_Full_Squat',
  name: 'Barbell Full Squat',
  primaryMuscles: ['quadriceps'],
  isCustom: false,
}

const myPress: ExerciseSummary = {
  id: '6f1c2a9e-1d2b-4c3a-9e8f-0a1b2c3d4e5f',
  name: 'My Band Press',
  primaryMuscles: ['chest'],
  isCustom: true,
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

  it('shows the empty state and keeps the search box and the Source and Muscle selects when nothing matches', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([], 0))

    renderCatalog()

    expect(await screen.findByText(/No exercises match/)).toBeInTheDocument()
    expect(screen.getByRole('searchbox', { name: 'Search exercises' })).toBeInTheDocument()
    for (const name of ['Source', 'Muscle']) {
      expect(screen.getByRole('combobox', { name })).toBeInTheDocument()
    }
  })

  it('offers exactly two selects, Source then Muscle', async () => {
    renderCatalog()

    await screen.findByRole('link', { name: 'Barbell Curl' })
    const selects = screen.getAllByRole('combobox')
    expect(selects).toHaveLength(2)
    expect(selects[0]).toBe(screen.getByRole('combobox', { name: 'Source' }))
    expect(selects[1]).toBe(screen.getByRole('combobox', { name: 'Muscle' }))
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

  it('drops the muscle filter and requests page 1 when Muscle is set back to Any', async () => {
    const user = userEvent.setup()

    const { router } = renderCatalog('/exercises?muscle=biceps&page=2')
    const muscle = await screen.findByRole('combobox', { name: 'Muscle' })
    expect(muscle).toHaveValue('biceps')

    await user.selectOptions(muscle, 'Any')

    await waitFor(() => expect(router.state.location.search).toEqual({}))
    await waitFor(() => expect(mockExerciseApi.list.mock.lastCall?.[0]).toStrictEqual({ page: 1, pageSize: 20 }))
  })

  it('sends the same list request for a URL carrying keys the list does not know as for the URL without them', async () => {
    const plain = renderCatalog('/exercises?muscle=biceps')
    await screen.findByRole('link', { name: 'Barbell Curl' })
    const [expected] = mockExerciseApi.list.mock.calls[0]
    expect(expected).toStrictEqual({ muscle: 'biceps', page: 1, pageSize: 20 })
    plain.unmount()
    mockExerciseApi.list.mockClear()

    renderCatalog('/exercises?muscle=biceps&equipment=barbell&level=expert&category=cardio')
    await screen.findByRole('link', { name: 'Barbell Curl' })

    expect(mockExerciseApi.list).toHaveBeenCalled()
    for (const [params] of mockExerciseApi.list.mock.calls) {
      expect(params).toStrictEqual(expected)
    }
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

  it('labels the search box and the Muscle select, which offers Any then every muscle, starting at Any', async () => {
    renderCatalog()

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByLabelText('Search exercises')).toHaveAttribute('type', 'search')
    expect(screen.getByRole('button', { name: 'Search' })).toBeInTheDocument()
    const muscle = screen.getByLabelText('Muscle')
    expect(muscle).toBe(screen.getByRole('combobox', { name: 'Muscle' }))
    const options = within(muscle).getAllByRole('option') as HTMLOptionElement[]
    expect(options.map((option) => [option.textContent, option.value])).toEqual([
      ['Any', ''],
      ...EXERCISE_MUSCLES.map((value) => [value, value]),
    ])
    expect(muscle).toHaveValue('')
  })

  it('shows the muscle filter and search held in the URL', async () => {
    renderCatalog('/exercises?search=curl&muscle=biceps')

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('searchbox', { name: 'Search exercises' })).toHaveValue('curl')
    expect(screen.getByRole('combobox', { name: 'Muscle' })).toHaveValue('biceps')
    expect(mockExerciseApi.list).toHaveBeenLastCalledWith(
      expect.objectContaining({ search: 'curl', muscle: 'biceps', page: 1 }),
    )
  })

  it('reads an unknown muscle in the URL as Any and sends no muscle', async () => {
    renderCatalog('/exercises?muscle=wings')

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('combobox', { name: 'Muscle' })).toHaveValue('')
    expect(mockExerciseApi.list).toHaveBeenCalled()
    for (const [params] of mockExerciseApi.list.mock.calls) {
      expect(params).not.toHaveProperty('muscle')
    }
  })

  it('offers All, Catalog and Mine in that order in the Source select, starting at All', async () => {
    renderCatalog()

    const source = await screen.findByRole('combobox', { name: 'Source' })
    expect(screen.getByLabelText('Source')).toBe(source)
    const options = within(source).getAllByRole('option')
    expect(options.map((option) => [option.textContent, (option as HTMLOptionElement).value])).toEqual([
      ['All', ''],
      ['Catalog', 'catalog'],
      ['Mine', 'mine'],
    ])
    expect(source).toHaveValue('')
  })

  it('requests page 1 of mine and puts source=mine in the URL when Mine is chosen, and drops both for All', async () => {
    const user = userEvent.setup()
    mockExerciseApi.list.mockResolvedValue(pageOf([myPress], 45, 2))

    const { router } = renderCatalog('/exercises?page=2')
    const source = await screen.findByRole('combobox', { name: 'Source' })

    await user.selectOptions(source, 'Mine')
    await waitFor(() =>
      expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ source: 'mine', page: 1 })),
    )
    expect(router.state.location.search).toEqual({ source: 'mine' })
    expect(source).toHaveValue('mine')

    await user.selectOptions(source, 'All')
    await waitFor(() => expect(router.state.location.search).toEqual({}))
    await waitFor(() => expect(mockExerciseApi.list.mock.lastCall?.[0]).not.toHaveProperty('source'))
    expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1 }))
  })

  it('selects Catalog and requests the catalog when the URL holds source=catalog', async () => {
    renderCatalog('/exercises?source=catalog')

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('combobox', { name: 'Source' })).toHaveValue('catalog')
    expect(screen.getByRole('option', { name: 'Catalog', selected: true })).toBeInTheDocument()
    expect(mockExerciseApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ source: 'catalog', page: 1 }))
  })

  it('reads an unknown source in the URL as All and sends no source', async () => {
    renderCatalog('/exercises?source=bogus')

    await screen.findByRole('link', { name: 'Barbell Curl' })
    expect(screen.getByRole('option', { name: 'All', selected: true })).toBeInTheDocument()
    expect(screen.getByRole('combobox', { name: 'Source' })).toHaveValue('')
    expect(mockExerciseApi.list).toHaveBeenCalled()
    for (const [params] of mockExerciseApi.list.mock.calls) {
      expect(params).not.toHaveProperty('source')
    }
  })

  it('shows Custom inside the list item of a custom exercise and not inside a catalog one', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl, myPress]))

    renderCatalog()

    await screen.findByRole('link', { name: 'My Band Press' })
    const [catalogItem, customItem] = within(screen.getByRole('list')).getAllByRole('listitem')
    expect(within(customItem).getByText('Custom')).toBeVisible()
    expect(within(catalogItem).queryByText('Custom')).not.toBeInTheDocument()
    expect(catalogItem).not.toHaveTextContent(/custom/i)
  })

  it('shows nothing but the name in the list item of a catalog exercise', async () => {
    mockExerciseApi.list.mockResolvedValue(pageOf([curl], 1))

    renderCatalog()

    await screen.findByRole('link', { name: 'Barbell Curl' })
    const [item] = within(screen.getByRole('list')).getAllByRole('listitem')
    expect(item.textContent).toBe('Barbell Curl')
  })

  it('links New exercise to the create form', async () => {
    renderCatalog()

    expect(await screen.findByRole('link', { name: 'New exercise' })).toHaveAttribute('href', '/exercises/new')
  })
})
