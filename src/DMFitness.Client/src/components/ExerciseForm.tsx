import { Link } from '@tanstack/react-router'
import { useId } from 'react'

import { zodResolver } from '@hookform/resolvers/zod'
import { type FieldErrors, useForm } from 'react-hook-form'
import { z } from 'zod'

import {
  EXERCISE_CATEGORIES,
  EXERCISE_EQUIPMENT,
  EXERCISE_FORCES,
  EXERCISE_INSTRUCTION_MAX_LENGTH,
  EXERCISE_INSTRUCTIONS_MAX_COUNT,
  EXERCISE_LEVELS,
  EXERCISE_MECHANICS,
  EXERCISE_MUSCLES,
  EXERCISE_NAME_MAX_LENGTH,
  type Exercise,
  type ExerciseInput,
} from '../types/exercise'
import { ApiError } from '../api/client'

import { ExerciseFieldError } from './ExerciseFieldError'
import { ExerciseMuscleGroup } from './ExerciseMuscleGroup'
import { ExerciseSelectField } from './ExerciseSelectField'

const focusRingClassName = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'
const textControlClassName = `min-h-6 w-full min-w-0 rounded-md border border-slate-300 bg-white px-2 py-1.5 aria-invalid:border-red-700 ${focusRingClassName}`
const labelClassName = 'text-sm font-medium text-slate-700'
const cancelClassName = `inline-flex min-h-6 min-w-6 items-center rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-900 hover:bg-slate-100 ${focusRingClassName}`

const DUPLICATE_NAME_MESSAGE = 'You already have a custom exercise with this name.'
const NOT_FOUND_MESSAGE = 'This exercise no longer exists.'
const SAVE_FAILED_MESSAGE = 'Could not save the exercise. Try again later.'

// An optional choice is '' in the form and null in the request.
const optionalChoice = <T extends readonly [string, ...string[]]>(values: T) =>
  z
    .string()
    .transform((value) => (value === '' ? null : value))
    .pipe(z.enum(values).nullable())

const muscles = z.array(z.string()).pipe(z.array(z.enum(EXERCISE_MUSCLES)))

// The form's one schema. Its output is the request body: one trimmed step per non-blank line.
const exerciseFormSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, { error: 'Enter a name.' })
    .max(EXERCISE_NAME_MAX_LENGTH, { error: `Name must be at most ${EXERCISE_NAME_MAX_LENGTH} characters.` }),
  level: z.string().pipe(z.enum(EXERCISE_LEVELS, { error: 'Choose a level.' })),
  category: z.string().pipe(z.enum(EXERCISE_CATEGORIES, { error: 'Choose a category.' })),
  force: optionalChoice(EXERCISE_FORCES),
  mechanic: optionalChoice(EXERCISE_MECHANICS),
  equipment: optionalChoice(EXERCISE_EQUIPMENT),
  primaryMuscles: muscles,
  secondaryMuscles: muscles,
  instructions: z
    .string()
    .transform((text) =>
      text
        .split('\n')
        .map((line) => line.trim())
        .filter((line) => line !== ''),
    )
    .refine((steps) => steps.length <= EXERCISE_INSTRUCTIONS_MAX_COUNT, {
      error: `Use at most ${EXERCISE_INSTRUCTIONS_MAX_COUNT} steps.`,
    })
    .refine((steps) => steps.every((step) => step.length <= EXERCISE_INSTRUCTION_MAX_LENGTH), {
      error: `Each step must be at most ${EXERCISE_INSTRUCTION_MAX_LENGTH} characters.`,
    }),
})

type ExerciseFormValues = z.input<typeof exerciseFormSchema>
type FieldName = keyof ExerciseFormValues

// Form order, which focus follows to the first error. Each name is also the key the API's 400
// errors use for that field.
const FIELD_ORDER: readonly FieldName[] = [
  'name', 'level', 'category', 'force', 'mechanic', 'equipment', 'primaryMuscles', 'secondaryMuscles', 'instructions',
]

function isFieldName(key: string): key is FieldName {
  return (FIELD_ORDER as readonly string[]).includes(key)
}

function formValues(exercise: Exercise | undefined): ExerciseFormValues {
  return {
    name: exercise?.name ?? '',
    level: exercise?.level ?? '',
    category: exercise?.category ?? '',
    force: exercise?.force ?? '',
    mechanic: exercise?.mechanic ?? '',
    equipment: exercise?.equipment ?? '',
    primaryMuscles: exercise?.primaryMuscles ?? [],
    secondaryMuscles: exercise?.secondaryMuscles ?? [],
    instructions: exercise?.instructions.join('\n') ?? '',
  }
}

interface SaveErrors {
  fields: Partial<Record<FieldName, string>>
  form: string | null
}

// Turns a rejected save into field messages and a form-level message, as the API reported them.
function saveErrors(err: unknown, isEdit: boolean): SaveErrors {
  if (!(err instanceof ApiError)) return { fields: {}, form: SAVE_FAILED_MESSAGE }
  if (err.status === 409) return { fields: { name: DUPLICATE_NAME_MESSAGE }, form: null }
  if (err.status === 404 && isEdit) return { fields: {}, form: NOT_FOUND_MESSAGE }
  const reported = err.status === 400 ? Object.entries(err.problem?.errors ?? {}) : []
  const fields: SaveErrors['fields'] = {}
  const other: string[] = []
  for (const [key, messages] of reported) {
    if (isFieldName(key)) fields[key] = messages.join(' ')
    else other.push(...messages)
  }
  if (Object.keys(fields).length === 0 && other.length === 0) return { fields, form: SAVE_FAILED_MESSAGE }
  return { fields, form: other.length > 0 ? other.join(' ') : null }
}

interface ExerciseFormProps {
  // The exercise being edited; absent on the create form.
  exercise?: Exercise
  // Sends the request. A rejection is shown on the form; what follows success is the caller's.
  onSave: (input: ExerciseInput) => Promise<unknown>
}

export function ExerciseForm({ exercise, onSave }: ExerciseFormProps) {
  const nameId = useId()
  const nameErrorId = useId()
  const instructionsId = useId()
  const instructionsHintId = useId()
  const instructionsErrorId = useId()
  const isEdit = exercise !== undefined

  const {
    register,
    handleSubmit,
    setError,
    setFocus,
    formState: { errors, isSubmitting },
  } = useForm<ExerciseFormValues, unknown, ExerciseInput>({
    resolver: zodResolver(exerciseFormSchema),
    defaultValues: formValues(exercise),
    // focusFirstError moves focus, in form order, after client-side and API errors alike.
    shouldFocusError: false,
  })

  function focusFirstError(failed: Partial<Record<FieldName, unknown>>) {
    const first = FIELD_ORDER.find((field) => failed[field] !== undefined)
    if (first !== undefined) setFocus(first)
  }

  async function save(input: ExerciseInput) {
    try {
      await onSave(input)
    } catch (err) {
      const { fields, form } = saveErrors(err, isEdit)
      for (const field of FIELD_ORDER) {
        const message = fields[field]
        if (message !== undefined) setError(field, { type: 'server', message })
      }
      if (form !== null) setError('root.server', { type: 'server', message: form })
      focusFirstError(fields)
    }
  }

  function handleInvalid(failed: FieldErrors<ExerciseFormValues>) {
    focusFirstError(failed)
  }

  const message = (field: FieldName) => errors[field]?.message
  const nameError = message('name')
  const instructionsError = message('instructions')
  const formError = errors.root?.server?.message

  return (
    <form noValidate className="flex flex-col gap-5" onSubmit={handleSubmit(save, handleInvalid)}>
      <div className="flex min-w-0 flex-col gap-1">
        <label htmlFor={nameId} className={labelClassName}>
          Name
        </label>
        <input
          id={nameId}
          type="text"
          autoComplete="off"
          {...register('name')}
          aria-invalid={nameError === undefined ? undefined : true}
          aria-describedby={nameError === undefined ? undefined : nameErrorId}
          className={textControlClassName}
        />
        <ExerciseFieldError id={nameErrorId} message={nameError} />
      </div>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <ExerciseSelectField
          label="Level"
          emptyLabel="Choose a level"
          options={EXERCISE_LEVELS}
          registration={register('level')}
          error={message('level')}
        />
        <ExerciseSelectField
          label="Category"
          emptyLabel="Choose a category"
          options={EXERCISE_CATEGORIES}
          registration={register('category')}
          error={message('category')}
        />
        <ExerciseSelectField
          label="Force"
          emptyLabel="None"
          options={EXERCISE_FORCES}
          registration={register('force')}
          error={message('force')}
        />
        <ExerciseSelectField
          label="Mechanic"
          emptyLabel="None"
          options={EXERCISE_MECHANICS}
          registration={register('mechanic')}
          error={message('mechanic')}
        />
        <ExerciseSelectField
          label="Equipment"
          emptyLabel="None"
          options={EXERCISE_EQUIPMENT}
          registration={register('equipment')}
          error={message('equipment')}
        />
      </div>
      <ExerciseMuscleGroup
        legend="Primary muscles"
        registration={register('primaryMuscles')}
        error={message('primaryMuscles')}
      />
      <ExerciseMuscleGroup
        legend="Secondary muscles"
        registration={register('secondaryMuscles')}
        error={message('secondaryMuscles')}
      />
      <div className="flex min-w-0 flex-col gap-1">
        <label htmlFor={instructionsId} className={labelClassName}>
          Instructions
        </label>
        <p id={instructionsHintId} className="text-sm text-slate-600">
          One step per line.
        </p>
        <textarea
          id={instructionsId}
          rows={8}
          {...register('instructions')}
          aria-invalid={instructionsError === undefined ? undefined : true}
          aria-describedby={
            instructionsError === undefined ? instructionsHintId : `${instructionsHintId} ${instructionsErrorId}`
          }
          className={textControlClassName}
        />
        <ExerciseFieldError id={instructionsErrorId} message={instructionsError} />
      </div>
      {formError === undefined ? null : (
        <p role="alert" className="rounded-md border border-red-300 bg-red-50 p-3 text-sm text-red-800">
          {formError}
        </p>
      )}
      <div className="flex flex-wrap items-center gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className={`min-h-6 min-w-6 rounded-md bg-blue-700 px-4 py-2 text-sm font-medium text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-60 ${focusRingClassName}`}
        >
          {isEdit ? 'Save changes' : 'Create exercise'}
        </button>
        {isEdit ? (
          <Link to="/exercises/$exerciseId" params={{ exerciseId: exercise.id }} className={cancelClassName}>
            Cancel
          </Link>
        ) : (
          <Link to="/exercises" className={cancelClassName}>
            Cancel
          </Link>
        )}
      </div>
    </form>
  )
}
