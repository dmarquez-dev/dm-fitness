import { useId } from 'react'

import type { UseFormRegisterReturn } from 'react-hook-form'

import { ExerciseFieldError } from './ExerciseFieldError'

interface ExerciseSelectFieldProps {
  label: string
  // The text of the first option, whose value is ''.
  emptyLabel: string
  options: readonly string[]
  registration: UseFormRegisterReturn
  error: string | undefined
}

// A labelled native select for the exercise form; each option's text is its value.
export function ExerciseSelectField({ label, emptyLabel, options, registration, error }: ExerciseSelectFieldProps) {
  const selectId = useId()
  const errorId = useId()

  return (
    <div className="flex min-w-0 flex-col gap-1">
      <label htmlFor={selectId} className="text-sm font-medium text-slate-700">
        {label}
      </label>
      <select
        id={selectId}
        {...registration}
        aria-invalid={error === undefined ? undefined : true}
        aria-describedby={error === undefined ? undefined : errorId}
        className="min-h-6 w-full min-w-0 rounded-md border border-slate-300 bg-white px-2 py-1.5 aria-invalid:border-red-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
      >
        <option value="">{emptyLabel}</option>
        {options.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
      <ExerciseFieldError id={errorId} message={error} />
    </div>
  )
}
