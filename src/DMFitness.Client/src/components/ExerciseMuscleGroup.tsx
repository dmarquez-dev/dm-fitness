import { useId } from 'react'

import type { UseFormRegisterReturn } from 'react-hook-form'

import { EXERCISE_MUSCLES } from '../types/exercise'

import { ExerciseFieldError } from './ExerciseFieldError'

interface ExerciseMuscleGroupProps {
  legend: string
  registration: UseFormRegisterReturn
  error: string | undefined
}

// A group named by its legend, with one checkbox per muscle, each named by the muscle. Its error
// describes the group.
export function ExerciseMuscleGroup({ legend, registration, error }: ExerciseMuscleGroupProps) {
  const errorId = useId()

  return (
    <fieldset aria-describedby={error === undefined ? undefined : errorId} className="flex min-w-0 flex-col gap-2">
      <legend className="mb-1 text-sm font-medium text-slate-700">{legend}</legend>
      <div className="grid grid-cols-1 gap-x-4 gap-y-1 sm:grid-cols-3">
        {EXERCISE_MUSCLES.map((muscle) => (
          <label key={muscle} className="flex min-h-6 min-w-0 items-center gap-2">
            <input
              type="checkbox"
              value={muscle}
              {...registration}
              className="size-6 shrink-0 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
            />
            <span className="min-w-0 wrap-anywhere">{muscle}</span>
          </label>
        ))}
      </div>
      <ExerciseFieldError id={errorId} message={error} />
    </fieldset>
  )
}
