import { Link } from '@tanstack/react-router'

import type { ExerciseSummary } from '../types/exercise'

import { ExerciseCustomMarker } from './ExerciseCustomMarker'

interface ExerciseListProps {
  exercises: ExerciseSummary[]
}

export function ExerciseList({ exercises }: ExerciseListProps) {
  return (
    <ul className="divide-y divide-slate-200 border-y border-slate-200">
      {exercises.map((exercise) => (
        <li key={exercise.id} className="py-3">
          <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
            <Link
              to="/exercises/$exerciseId"
              params={{ exerciseId: exercise.id }}
              className="min-w-0 font-medium text-blue-800 underline wrap-anywhere hover:text-blue-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
            >
              {exercise.name}
            </Link>
            {exercise.isCustom ? <ExerciseCustomMarker /> : null}
          </div>
          <p className="text-sm text-slate-600">
            {exercise.level} · {exercise.category}
          </p>
        </li>
      ))}
    </ul>
  )
}
