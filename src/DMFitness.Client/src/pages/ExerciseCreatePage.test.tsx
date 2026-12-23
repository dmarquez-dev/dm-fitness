import { screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import { EXERCISE_MUSCLES, type Exercise } from '../types/exercise'
import { authApi } from '../api/authApi'
import { ApiError } from '../api/client'
import { exerciseApi } from '../api/exerciseApi'

import { routeTree } from '../router'
import { renderWithProviders } from '../test/renderWithProviders'
import { ExerciseCreatePage } from './ExerciseCreatePage'

vi.mock('../api/authApi')
vi.mock('../api/exerciseApi')

const mockExerciseApi = vi.mocked(exerciseApi)

const saved: Exercise = {
  id: '6f1c2a9e-1d2b-4c3a-9e8f-0a1b2c3d4e5f',
  name: 'Band Chest Press',
  primaryMuscles: ['chest', 'triceps'],
  secondaryMuscles: ['shoulders'],
  instructions: ['Anchor the band behind you.', 'Press forward until your arms are straight.'],
  isCustom: true,
}

function renderForm() {
  return renderWithProviders(<ExerciseCreatePage />, { initialEntries: ['/exercises/new'] })
}

const nameBox = () => screen.getByRole('textbox', { name: 'Name' })
const instructionsBox = () => screen.getByRole('textbox', { name: 'Instructions' })
const submitButton = () => screen.getByRole('button', { name: 'Create exercise' })

// Name is the only field a create needs.
async function fillName(user: UserEvent) {
  await user.type(nameBox(), 'Band Chest Press')
}

async function replaceText(user: UserEvent, box: HTMLElement, text: string) {
  await user.clear(box)
  await user.click(box)
  await user.paste(text)
}

describe('ExerciseCreatePage', () => {
  it('shows the heading, every control by its label in form order, and a Cancel link to the list', async () => {
    renderForm()

    expect(await screen.findByRole('heading', { level: 1, name: 'New exercise' })).toBeInTheDocument()
    expect(screen.getByLabelText('Name')).toBe(nameBox())
    for (const name of ['Primary muscles', 'Secondary muscles']) {
      const group = screen.getByRole('group', { name })
      const boxes = within(group).getAllByRole('checkbox')
      expect(boxes.map((box) => (box as HTMLInputElement).value)).toEqual([...EXERCISE_MUSCLES])
      for (const muscle of EXERCISE_MUSCLES) {
        expect(within(group).getByRole('checkbox', { name: muscle })).toBeInTheDocument()
      }
    }
    expect(screen.getByLabelText('Instructions')).toBe(instructionsBox())
    expect(instructionsBox().tagName).toBe('TEXTAREA')
    expect(instructionsBox()).toHaveAccessibleDescription('One step per line.')
    expect(submitButton()).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Cancel' })).toHaveAttribute('href', '/exercises')

    const order = [
      nameBox(),
      screen.getByRole('group', { name: 'Primary muscles' }),
      screen.getByRole('group', { name: 'Secondary muscles' }),
      instructionsBox(),
      submitButton(),
    ]
    for (let index = 1; index < order.length; index += 1) {
      expect(order[index - 1].compareDocumentPosition(order[index]) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    }
  })

  it('offers no select, exactly the Name and Instructions text boxes, and exactly the two muscle groups', async () => {
    renderForm()

    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    expect(screen.queryAllByRole('combobox')).toHaveLength(0)
    const textboxes = screen.getAllByRole('textbox')
    expect(textboxes).toHaveLength(2)
    expect(textboxes[0]).toBe(nameBox())
    expect(textboxes[1]).toBe(instructionsBox())
    const groups = screen.getAllByRole('group')
    expect(groups).toHaveLength(2)
    expect(groups[0]).toBe(screen.getByRole('group', { name: 'Primary muscles' }))
    expect(groups[1]).toBe(screen.getByRole('group', { name: 'Secondary muscles' }))
  })

  it('opens from the list, sends every control as the input, and shows the saved exercise', async () => {
    const user = userEvent.setup()
    vi.mocked(authApi.me).mockResolvedValue({ sub: 'user-1', name: 'Ada Lovelace', email: null })
    mockExerciseApi.list.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
    mockExerciseApi.create.mockResolvedValue(saved)
    mockExerciseApi.get.mockResolvedValue(saved)

    const { router } = renderWithProviders(null, { routeTree, initialEntries: ['/exercises'] })
    await user.click(await screen.findByRole('link', { name: 'New exercise' }))
    expect(await screen.findByRole('heading', { level: 1, name: 'New exercise' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/exercises/new')

    await user.type(nameBox(), '  Band Chest Press  ')
    const primary = screen.getByRole('group', { name: 'Primary muscles' })
    await user.click(within(primary).getByRole('checkbox', { name: 'chest' }))
    await user.click(within(primary).getByRole('checkbox', { name: 'triceps' }))
    await user.click(within(screen.getByRole('group', { name: 'Secondary muscles' })).getByRole('checkbox', { name: 'shoulders' }))
    await replaceText(
      user,
      instructionsBox(),
      '  Anchor the band behind you.  \n\n   \nPress forward until your arms are straight.\n',
    )
    await user.click(submitButton())

    await waitFor(() => expect(router.state.location.pathname).toBe(`/exercises/${saved.id}`))
    expect(mockExerciseApi.create).toHaveBeenCalledTimes(1)
    expect(mockExerciseApi.create.mock.calls[0][0]).toStrictEqual({
      name: 'Band Chest Press',
      primaryMuscles: ['chest', 'triceps'],
      secondaryMuscles: ['shoulders'],
      instructions: ['Anchor the band behind you.', 'Press forward until your arms are straight.'],
    })
    expect(await screen.findByRole('heading', { level: 1, name: 'Band Chest Press' })).toBeInTheDocument()
  })

  it('sends exactly the name and three empty lists when only Name is filled', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockResolvedValue(saved)

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(submitButton())

    await waitFor(() => expect(mockExerciseApi.create).toHaveBeenCalledTimes(1))
    expect(mockExerciseApi.create.mock.calls[0][0]).toStrictEqual({
      name: 'Band Chest Press',
      primaryMuscles: [],
      secondaryMuscles: [],
      instructions: [],
    })
  })

  it('sends [] for instructions made only of blank lines', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockResolvedValue(saved)

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await replaceText(user, instructionsBox(), ' \n  \n')
    await user.click(submitButton())

    await waitFor(() => expect(mockExerciseApi.create).toHaveBeenCalledTimes(1))
    expect(mockExerciseApi.create).toHaveBeenCalledWith(expect.objectContaining({ instructions: [] }))
  })

  type Rule = {
    rule: string
    field: () => HTMLElement
    breakRule: (user: UserEvent) => Promise<void>
    description: string
  }

  it.each<Rule>([
    {
      rule: 'Name blank after trimming',
      field: nameBox,
      breakRule: (user) => replaceText(user, nameBox(), '   '),
      description: 'Enter a name.',
    },
    {
      rule: 'Name over 100 characters after trimming',
      field: nameBox,
      breakRule: (user) => replaceText(user, nameBox(), ` ${'a'.repeat(101)} `),
      description: 'Name must be at most 100 characters.',
    },
    {
      rule: 'Instructions with more than 30 steps',
      field: instructionsBox,
      breakRule: (user) =>
        replaceText(user, instructionsBox(), Array.from({ length: 31 }, (_, index) => `Step ${index + 1}`).join('\n')),
      description: 'One step per line. Use at most 30 steps.',
    },
    {
      rule: 'Instructions with a step over 1000 characters',
      field: instructionsBox,
      breakRule: (user) => replaceText(user, instructionsBox(), `Short step.\n${'b'.repeat(1001)}`),
      description: 'One step per line. Each step must be at most 1000 characters.',
    },
  ])('describes the field with its message, marks it invalid and sends nothing: $rule', async ({ field, breakRule, description }) => {
    const user = userEvent.setup()

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await breakRule(user)
    await user.click(submitButton())

    await waitFor(() => expect(field()).toHaveAttribute('aria-invalid', 'true'))
    expect(field()).toHaveAccessibleDescription(description)
    expect(mockExerciseApi.create).not.toHaveBeenCalled()
  })

  it('accepts exactly 30 steps of 1000 characters and a 100-character name once trimmed', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockResolvedValue(saved)
    const steps = Array.from({ length: 30 }, (_, index) => `${index}`.padEnd(1000, 'c'))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await replaceText(user, nameBox(), `  ${'n'.repeat(100)}  `)
    await replaceText(user, instructionsBox(), steps.join('\n'))
    await user.click(submitButton())

    await waitFor(() => expect(mockExerciseApi.create).toHaveBeenCalledTimes(1))
    expect(mockExerciseApi.create).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'n'.repeat(100), instructions: steps }),
    )
  })

  it('moves focus to Name and sends nothing when an empty form is submitted', async () => {
    const user = userEvent.setup()

    renderForm()
    await user.click(await screen.findByRole('button', { name: 'Create exercise' }))

    await waitFor(() => expect(nameBox()).toHaveFocus())
    expect(nameBox()).toHaveAccessibleDescription('Enter a name.')
    expect(mockExerciseApi.create).not.toHaveBeenCalled()
  })

  it('moves focus to Instructions when only the instructions break a rule', async () => {
    const user = userEvent.setup()

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await replaceText(user, instructionsBox(), Array.from({ length: 31 }, (_, index) => `Step ${index + 1}`).join('\n'))
    await user.click(submitButton())

    await waitFor(() => expect(instructionsBox()).toHaveFocus())
    expect(mockExerciseApi.create).not.toHaveBeenCalled()
  })

  it('moves focus to the first Secondary muscles box when the API rejects the secondary muscles and the instructions', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(
      new ApiError(400, {
        status: 400,
        errors: { instructions: ['Step 1 is too long.'], secondaryMuscles: ['Choose known muscles.'] },
      }),
    )

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(submitButton())

    const secondary = screen.getByRole('group', { name: 'Secondary muscles' })
    await waitFor(() => expect(within(secondary).getByRole('checkbox', { name: EXERCISE_MUSCLES[0] })).toHaveFocus())
    expect(secondary).toHaveAccessibleDescription('Choose known muscles.')
    expect(instructionsBox()).toHaveAccessibleDescription('One step per line. Step 1 is too long.')
  })

  it('shows the API field errors of a 400 on their fields and keeps every typed value', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(
      new ApiError(400, {
        status: 400,
        errors: {
          name: ['Name is not allowed.'],
          instructions: ['Step 1 must not be blank.', 'Step 2 is too long.'],
          primaryMuscles: ['Choose known muscles.'],
        },
      }),
    )

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(within(screen.getByRole('group', { name: 'Primary muscles' })).getByRole('checkbox', { name: 'chest' }))
    await replaceText(user, instructionsBox(), 'Anchor the band.\nPress.')
    await user.click(submitButton())

    await waitFor(() => expect(nameBox()).toHaveAttribute('aria-invalid', 'true'))
    expect(nameBox()).toHaveAccessibleDescription('Name is not allowed.')
    expect(instructionsBox()).toHaveAttribute('aria-invalid', 'true')
    expect(instructionsBox()).toHaveAccessibleDescription(
      'One step per line. Step 1 must not be blank. Step 2 is too long.',
    )
    expect(screen.getByRole('group', { name: 'Primary muscles' })).toHaveAccessibleDescription('Choose known muscles.')
    expect(nameBox()).toHaveFocus()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(nameBox()).toHaveValue('Band Chest Press')
    expect(within(screen.getByRole('group', { name: 'Primary muscles' })).getByRole('checkbox', { name: 'chest' })).toBeChecked()
    expect(instructionsBox()).toHaveValue('Anchor the band.\nPress.')
  })

  it('shows a 400 error under an unknown key in the form-level alert', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(
      new ApiError(400, { status: 400, errors: { owner: ['The owner could not be read.'] } }),
    )

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(submitButton())

    expect(await screen.findByRole('alert')).toHaveTextContent(/^The owner could not be read\.$/)
  })

  it('shows a 409 on Name, moves focus there and keeps every typed value', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(new ApiError(409, { status: 409, title: 'Conflict' }))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(within(screen.getByRole('group', { name: 'Secondary muscles' })).getByRole('checkbox', { name: 'shoulders' }))
    await replaceText(user, instructionsBox(), 'Anchor the band.')
    await user.click(submitButton())

    await waitFor(() => expect(nameBox()).toHaveAttribute('aria-invalid', 'true'))
    expect(nameBox()).toHaveAccessibleDescription('You already have a custom exercise with this name.')
    expect(nameBox()).toHaveFocus()
    expect(nameBox()).toHaveValue('Band Chest Press')
    expect(
      within(screen.getByRole('group', { name: 'Secondary muscles' })).getByRole('checkbox', { name: 'shoulders' }),
    ).toBeChecked()
    expect(instructionsBox()).toHaveValue('Anchor the band.')
  })

  it('shows the save failure in an alert above the submit button when the API answers 500', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(new ApiError(500, null))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(submitButton())

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent(/^Could not save the exercise\. Try again later\.$/)
    expect(alert.compareDocumentPosition(submitButton()) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    expect(nameBox()).toHaveValue('Band Chest Press')
  })

  it('shows the save failure alert when the request gets no response', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(new TypeError('Failed to fetch'))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillName(user)
    await user.click(submitButton())

    expect(await screen.findByRole('alert')).toHaveTextContent(/^Could not save the exercise\. Try again later\.$/)
  })
})
