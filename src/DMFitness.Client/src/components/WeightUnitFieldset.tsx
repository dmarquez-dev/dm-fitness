import { useId } from 'react'

import { WEIGHT_UNITS, type WeightUnit } from '../types/settings'

const unitLabels: Record<WeightUnit, string> = {
  kg: 'Kilograms (kg)',
  lb: 'Pounds (lb)',
}

interface WeightUnitFieldsetProps {
  value: WeightUnit
  onChange: (unit: WeightUnit) => void
}

// Native radios sharing one name, so the arrow keys move between them and choose as they go. Each
// radio is 24 by 24 CSS pixels (WCAG 2.2, 2.5.8).
export function WeightUnitFieldset({ value, onChange }: WeightUnitFieldsetProps) {
  const name = useId()

  return (
    <fieldset className="min-w-0">
      <legend className="mb-2 font-medium text-slate-600">Weight unit</legend>
      <div className="flex flex-wrap gap-x-6 gap-y-2">
        {WEIGHT_UNITS.map((unit) => (
          <label key={unit} className="flex items-center gap-2">
            <input
              type="radio"
              name={name}
              value={unit}
              checked={value === unit}
              onChange={() => onChange(unit)}
              className="size-6 shrink-0 accent-blue-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
            />
            {unitLabels[unit]}
          </label>
        ))}
      </div>
    </fieldset>
  )
}
