import { useId } from 'react'

interface ExerciseFilterSelectProps {
  label: string
  options: readonly string[]
  value: string
  onChange: (value: string) => void
}

// A native select whose first option, Any (value empty), means no filter.
export function ExerciseFilterSelect({ label, options, value, onChange }: ExerciseFilterSelectProps) {
  const selectId = useId()

  return (
    <div className="flex min-w-0 flex-col gap-1">
      <label htmlFor={selectId} className="text-sm font-medium text-slate-700">
        {label}
      </label>
      <select
        id={selectId}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className="w-full min-w-0 rounded-md border border-slate-300 bg-white px-2 py-1.5 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
      >
        <option value="">Any</option>
        {options.map((option) => (
          <option key={option} value={option}>
            {option}
          </option>
        ))}
      </select>
    </div>
  )
}
