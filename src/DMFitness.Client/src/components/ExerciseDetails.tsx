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
  return (
    <>
      <h1 className="mb-4 text-2xl font-semibold wrap-anywhere">{exercise.name}</h1>
      {exercise.isCustom ? (
        <p className="mb-4">
          <ExerciseCustomMarker />
        </p>
      ) : null}
      {actions}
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
