import { screen, waitFor, within } from '@testing-library/react'
import userEvent, { type UserEvent } from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import {
  EXERCISE_CATEGORIES,
  EXERCISE_EQUIPMENT,
  EXERCISE_FORCES,
  EXERCISE_LEVELS,
  EXERCISE_MECHANICS,
  EXERCISE_MUSCLES,
  type Exercise,
} from '../types/exercise'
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
  force: 'push',
  level: 'intermediate',
  mechanic: 'compound',
  equipment: 'bands',
  primaryMuscles: ['chest', 'triceps'],
  secondaryMuscles: ['shoulders'],
  instructions: ['Anchor the band behind you.', 'Press forward until your arms are straight.'],
  category: 'strength',
  isCustom: true,
}

function renderForm() {
  return renderWithProviders(<ExerciseCreatePage />, { initialEntries: ['/exercises/new'] })
}

const nameBox = () => screen.getByRole('textbox', { name: 'Name' })
const instructionsBox = () => screen.getByRole('textbox', { name: 'Instructions' })
const submitButton = () => screen.getByRole('button', { name: 'Create exercise' })

// Name, Level and Category: the fields a create needs, with valid values.
async function fillRequired(user: UserEvent) {
  await user.type(nameBox(), 'Band Chest Press')
  await user.selectOptions(screen.getByRole('combobox', { name: 'Level' }), 'intermediate')
  await user.selectOptions(screen.getByRole('combobox', { name: 'Category' }), 'strength')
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
    const expectedSelects: [string, string, readonly string[]][] = [
      ['Level', 'Choose a level', EXERCISE_LEVELS],
      ['Category', 'Choose a category', EXERCISE_CATEGORIES],
      ['Force', 'None', EXERCISE_FORCES],
      ['Mechanic', 'None', EXERCISE_MECHANICS],
      ['Equipment', 'None', EXERCISE_EQUIPMENT],
    ]
    for (const [name, emptyText, values] of expectedSelects) {
      const select = screen.getByRole('combobox', { name })
      expect(screen.getByLabelText(name)).toBe(select)
      const options = within(select).getAllByRole('option') as HTMLOptionElement[]
      expect(options.map((option) => [option.textContent, option.value])).toEqual([
        [emptyText, ''],
        ...values.map((value) => [value, value]),
      ])
    }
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
      ...['Level', 'Category', 'Force', 'Mechanic', 'Equipment'].map((name) => screen.getByRole('combobox', { name })),
      screen.getByRole('group', { name: 'Primary muscles' }),
      screen.getByRole('group', { name: 'Secondary muscles' }),
      instructionsBox(),
      submitButton(),
    ]
    for (let index = 1; index < order.length; index += 1) {
      expect(order[index - 1].compareDocumentPosition(order[index]) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
    }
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
    await user.selectOptions(screen.getByRole('combobox', { name: 'Level' }), 'intermediate')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Category' }), 'strength')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Force' }), 'push')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Mechanic' }), 'compound')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Equipment' }), 'bands')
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
    expect(mockExerciseApi.create).toHaveBeenCalledWith({
      name: 'Band Chest Press',
      force: 'push',
      level: 'intermediate',
      mechanic: 'compound',
      equipment: 'bands',
      primaryMuscles: ['chest', 'triceps'],
      secondaryMuscles: ['shoulders'],
      instructions: ['Anchor the band behind you.', 'Press forward until your arms are straight.'],
      category: 'strength',
    })
    expect(await screen.findByRole('heading', { level: 1, name: 'Band Chest Press' })).toBeInTheDocument()
  })

  it('sends null for each None, [] for no muscles and for blank instructions', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockResolvedValue(saved)

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillRequired(user)
    await replaceText(user, instructionsBox(), ' \n  \n')
    await user.click(submitButton())

    await waitFor(() => expect(mockExerciseApi.create).toHaveBeenCalledTimes(1))
    expect(mockExerciseApi.create).toHaveBeenCalledWith({
      name: 'Band Chest Press',
      force: null,
      level: 'intermediate',
      mechanic: null,
      equipment: null,
      primaryMuscles: [],
      secondaryMuscles: [],
      instructions: [],
      category: 'strength',
    })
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
      rule: 'Level not chosen',
      field: () => screen.getByRole('combobox', { name: 'Level' }),
      breakRule: async (user) => user.selectOptions(screen.getByRole('combobox', { name: 'Level' }), ''),
      description: 'Choose a level.',
    },
    {
      rule: 'Category not chosen',
      field: () => screen.getByRole('combobox', { name: 'Category' }),
      breakRule: async (user) => user.selectOptions(screen.getByRole('combobox', { name: 'Category' }), ''),
      description: 'Choose a category.',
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
    await fillRequired(user)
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
    await fillRequired(user)
    await replaceText(user, nameBox(), `  ${'n'.repeat(100)}  `)
    await replaceText(user, instructionsBox(), steps.join('\n'))
    await user.click(submitButton())

    await waitFor(() => expect(mockExerciseApi.create).toHaveBeenCalledTimes(1))
    expect(mockExerciseApi.create).toHaveBeenCalledWith(
      expect.objectContaining({ name: 'n'.repeat(100), instructions: steps }),
    )
  })

  it('moves focus to Name when an empty form is submitted', async () => {
    const user = userEvent.setup()

    renderForm()
    await user.click(await screen.findByRole('button', { name: 'Create exercise' }))

    await waitFor(() => expect(nameBox()).toHaveFocus())
    expect(nameBox()).toHaveAccessibleDescription('Enter a name.')
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveAccessibleDescription('Choose a level.')
    expect(screen.getByRole('combobox', { name: 'Category' })).toHaveAccessibleDescription('Choose a category.')
  })

  it('moves focus to Level when only the level is missing', async () => {
    const user = userEvent.setup()

    renderForm()
    await user.type(await screen.findByRole('textbox', { name: 'Name' }), 'Band Chest Press')
    await user.selectOptions(screen.getByRole('combobox', { name: 'Category' }), 'strength')
    await user.click(submitButton())

    await waitFor(() => expect(screen.getByRole('combobox', { name: 'Level' })).toHaveFocus())
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveAccessibleDescription('Choose a level.')
    expect(mockExerciseApi.create).not.toHaveBeenCalled()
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
    await fillRequired(user)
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
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveValue('intermediate')
    expect(screen.getByRole('combobox', { name: 'Category' })).toHaveValue('strength')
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
    await fillRequired(user)
    await user.click(submitButton())

    expect(await screen.findByRole('alert')).toHaveTextContent(/^The owner could not be read\.$/)
  })

  it('shows a 409 on Name, moves focus there and keeps every typed value', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(new ApiError(409, { status: 409, title: 'Conflict' }))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillRequired(user)
    await user.selectOptions(screen.getByRole('combobox', { name: 'Force' }), 'push')
    await replaceText(user, instructionsBox(), 'Anchor the band.')
    await user.click(submitButton())

    await waitFor(() => expect(nameBox()).toHaveAttribute('aria-invalid', 'true'))
    expect(nameBox()).toHaveAccessibleDescription('You already have a custom exercise with this name.')
    expect(nameBox()).toHaveFocus()
    expect(nameBox()).toHaveValue('Band Chest Press')
    expect(screen.getByRole('combobox', { name: 'Level' })).toHaveValue('intermediate')
    expect(screen.getByRole('combobox', { name: 'Category' })).toHaveValue('strength')
    expect(screen.getByRole('combobox', { name: 'Force' })).toHaveValue('push')
    expect(instructionsBox()).toHaveValue('Anchor the band.')
  })

  it('shows the save failure in an alert above the submit button when the API answers 500', async () => {
    const user = userEvent.setup()
    mockExerciseApi.create.mockRejectedValue(new ApiError(500, null))

    renderForm()
    await screen.findByRole('heading', { level: 1, name: 'New exercise' })
    await fillRequired(user)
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
    await fillRequired(user)
    await user.click(submitButton())

    expect(await screen.findByRole('alert')).toHaveTextContent(/^Could not save the exercise\. Try again later\.$/)
  })
})
