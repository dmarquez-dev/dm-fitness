import { type ReactNode, useId } from 'react'

import type { Exercise } from '../types/exercise'

import { ExerciseCustomMarker } from './ExerciseCustomMarker'

interface ExerciseDetailsProps {
  exercise: Exercise
  // Shown below the heading, such as the owner's Edit and Delete.
  actions?: ReactNode
}

interface HeadedListProps {
  heading: string
  items: string[]
  ordered?: boolean
}

// A level-2 heading that also names its list, so the list is findable by that name.
function HeadedList({ heading, items, ordered = false }: HeadedListProps) {
  const headingId = useId()
  const ListTag = ordered ? 'ol' : 'ul'

  return (
    <section className="mt-6">
      <h2 id={headingId} className="mb-2 text-lg font-semibold">
        {heading}
      </h2>
      <ListTag aria-labelledby={headingId} className={ordered ? 'list-decimal space-y-2 pl-6' : 'list-disc pl-6'}>
        {items.map((item, index) => (
          <li key={index} className="wrap-anywhere">
            {item}
          </li>
        ))}
      </ListTag>
    </section>
  )
}

export function ExerciseDetails({ exercise, actions }: ExerciseDetailsProps) {
  // Nullable fields are listed only when present, so a missing value is never shown as text.
  const facts: { label: string; value: string | null }[] = [
    { label: 'Level', value: exercise.level },
    { label: 'Category', value: exercise.category },
    { label: 'Equipment', value: exercise.equipment },
    { label: 'Force', value: exercise.force },
    { label: 'Mechanic', value: exercise.mechanic },
  ]

  return (
    <>
      <h1 className="mb-4 text-2xl font-semibold wrap-anywhere">{exercise.name}</h1>
      {exercise.isCustom ? (
        <p className="mb-4">
          <ExerciseCustomMarker />
        </p>
      ) : null}
      {actions}
      <dl className="flex flex-col gap-1">
        {facts.map(({ label, value }) =>
          value === null ? null : (
            <div key={label} className="flex min-w-0 gap-2">
              <dt className="font-medium text-slate-600">{label}</dt>
              <dd className="min-w-0 wrap-anywhere">{value}</dd>
            </div>
          ),
        )}
      </dl>
      <HeadedList heading="Primary muscles" items={exercise.primaryMuscles} />
      {exercise.secondaryMuscles.length > 0 ? (
        <HeadedList heading="Secondary muscles" items={exercise.secondaryMuscles} />
      ) : null}
      {exercise.instructions.length > 0 ? (
        <HeadedList heading="Instructions" items={exercise.instructions} ordered />
      ) : null}
    </>
  )
}
