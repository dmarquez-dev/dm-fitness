import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import type { Exercise } from '../types/exercise'
import { ApiError } from '../api/client'
import { exerciseApi } from '../api/exerciseApi'

import { renderWithProviders } from '../test/renderWithProviders'
import { ExerciseDetailPage } from './ExerciseDetailPage'

vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const curl: Exercise = {
  id: 'Barbell_Curl',
  name: 'Barbell Curl',
  primaryMuscles: ['biceps'],
  secondaryMuscles: ['forearms'],
  instructions: ['Stand up holding the bar.', 'Curl the weights forward.', 'Slowly lower the bar.'],
  isCustom: false,
}

const myPress: Exercise = {
  id: '6f1c2a9e-1d2b-4c3a-9e8f-0a1b2c3d4e5f',
  name: 'My Band Press',
  primaryMuscles: ['chest'],
  secondaryMuscles: [],
  instructions: ['Anchor the band.', 'Press forward.'],
  isCustom: true,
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

  it('shows no description term and exactly the Primary muscles, Secondary muscles and Instructions headings', async () => {
    mockExerciseApi.get.mockResolvedValue(curl)

    renderDetail()

    const main = await screen.findByRole('main')
    await within(main).findByRole('heading', { level: 1, name: 'Barbell Curl' })
    expect(within(main).queryAllByRole('term')).toHaveLength(0)
    const headings = within(main).getAllByRole('heading', { level: 2 })
    expect(headings).toHaveLength(3)
    expect(headings[0]).toBe(within(main).getByRole('heading', { name: 'Primary muscles' }))
    expect(headings[1]).toBe(within(main).getByRole('heading', { name: 'Secondary muscles' }))
    expect(headings[2]).toBe(within(main).getByRole('heading', { name: 'Instructions' }))
  })

  it('shows no Secondary muscles and no Instructions heading when the exercise has neither', async () => {
    mockExerciseApi.get.mockResolvedValue({ ...curl, secondaryMuscles: [], instructions: [] })

    renderDetail()

    const main = await screen.findByRole('main')
    await within(main).findByRole('heading', { level: 1, name: 'Barbell Curl' })
    expect(within(main).getByRole('heading', { name: 'Primary muscles' })).toBeInTheDocument()
    expect(within(main).queryByRole('heading', { name: 'Secondary muscles' })).not.toBeInTheDocument()
    expect(within(main).queryByRole('heading', { name: 'Instructions' })).not.toBeInTheDocument()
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

  it('shows Custom outside the heading, an Edit link and a Delete button for a custom exercise', async () => {
    mockExerciseApi.get.mockResolvedValue(myPress)

    renderDetail(myPress.id)

    const heading = await screen.findByRole('heading', { level: 1, name: 'My Band Press' })
    const marker = screen.getByText('Custom')
    expect(marker).toBeVisible()
    expect(heading).not.toContainElement(marker)
    expect(screen.getByRole('link', { name: 'Edit' })).toHaveAttribute('href', `/exercises/${myPress.id}/edit`)
    expect(screen.getByRole('button', { name: 'Delete' })).toBeInTheDocument()
  })

  it('shows no Custom text, no Edit link and no Delete button for a catalog exercise', async () => {
    mockExerciseApi.get.mockResolvedValue(curl)

    renderDetail()

    const main = await screen.findByRole('main')
    await within(main).findByRole('heading', { level: 1, name: 'Barbell Curl' })
    expect(main).not.toHaveTextContent(/custom/i)
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument()
  })

  it('asks for confirmation naming the exercise, and Cancel deletes nothing and keeps the exercise shown', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)

    renderDetail(myPress.id)
    await user.click(await screen.findByRole('button', { name: 'Delete' }))

    const dialog = screen.getByRole('alertdialog', { name: 'Delete exercise' })
    expect(dialog).toHaveTextContent('My Band Press')
    expect(within(dialog).getByRole('button', { name: 'Delete' })).toBeInTheDocument()
    expect(mockExerciseApi.remove).not.toHaveBeenCalled()

    await user.click(within(dialog).getByRole('button', { name: 'Cancel' }))

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(mockExerciseApi.remove).not.toHaveBeenCalled()
    expect(screen.getByRole('heading', { level: 1, name: 'My Band Press' })).toBeInTheDocument()
  })

  it('moves focus to Cancel when the confirmation opens and back to Delete after Cancel and after Escape', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)

    renderDetail(myPress.id)
    const pageDelete = await screen.findByRole('button', { name: 'Delete' })

    await user.click(pageDelete)
    expect(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Cancel' })).toHaveFocus()
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Cancel' }))
    expect(pageDelete).toHaveFocus()

    await user.click(pageDelete)
    expect(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Cancel' })).toHaveFocus()
    await user.keyboard('{Escape}')
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(pageDelete).toHaveFocus()
    expect(mockExerciseApi.remove).not.toHaveBeenCalled()
  })

  it('keeps focus inside the confirmation when Tab moves past its last button', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)

    renderDetail(myPress.id)
    await user.click(await screen.findByRole('button', { name: 'Delete' }))
    const dialog = screen.getByRole('alertdialog')

    await user.tab()
    expect(within(dialog).getByRole('button', { name: 'Delete' })).toHaveFocus()
    await user.tab()
    expect(within(dialog).getByRole('button', { name: 'Cancel' })).toHaveFocus()
    await user.tab({ shift: true })
    expect(within(dialog).getByRole('button', { name: 'Delete' })).toHaveFocus()
  })

  it('keeps Tab and Escape working in the confirmation after a pointer press outside its buttons', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)

    renderDetail(myPress.id)
    const pageDelete = await screen.findByRole('button', { name: 'Delete' })
    await user.click(pageDelete)
    const dialog = screen.getByRole('alertdialog', { name: 'Delete exercise' })
    const dialogButtons = within(dialog).getAllByRole('button')
    // The backdrop has no role, so it is reached as the dialog's parent.
    const backdrop = dialog.parentElement as HTMLElement

    await user.click(backdrop)
    expect(screen.getByRole('alertdialog')).toBe(dialog)
    await user.tab()
    expect(dialogButtons).toContain(document.activeElement)

    await user.click(within(dialog).getByRole('heading', { name: 'Delete exercise' }))
    await user.tab()
    expect(dialogButtons).toContain(document.activeElement)

    await user.click(backdrop)
    await user.keyboard('{Escape}')
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(pageDelete).toHaveFocus()
    expect(mockExerciseApi.remove).not.toHaveBeenCalled()
  })

  it('deletes the exercise and returns to the list when the confirmation is accepted', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)
    mockExerciseApi.remove.mockResolvedValue(undefined)

    const { router } = renderDetail(myPress.id)
    await user.click(await screen.findByRole('button', { name: 'Delete' }))
    await user.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Delete' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/exercises'))
    expect(mockExerciseApi.remove).toHaveBeenCalledTimes(1)
    expect(mockExerciseApi.remove).toHaveBeenCalledWith(myPress.id)
  })

  it('keeps the confirmation open with an alert when the delete fails', async () => {
    const user = userEvent.setup()
    mockExerciseApi.get.mockResolvedValue(myPress)
    mockExerciseApi.remove.mockRejectedValue(new ApiError(500, null))

    const { router } = renderDetail(myPress.id)
    await user.click(await screen.findByRole('button', { name: 'Delete' }))
    const dialog = screen.getByRole('alertdialog', { name: 'Delete exercise' })
    await user.click(within(dialog).getByRole('button', { name: 'Delete' }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      /^Could not delete this exercise\. Try again later\.$/,
    )
    expect(screen.getByRole('alertdialog', { name: 'Delete exercise' })).toBe(dialog)
    expect(router.state.location.pathname).toBe(`/exercises/${myPress.id}`)
  })
})
