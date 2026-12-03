import { Link } from '@tanstack/react-router'

import { useQuery } from '@tanstack/react-query'

import { exerciseQueryOptions } from '../api/exerciseQueries'
import { ExerciseDetails } from '../components/ExerciseDetails'

interface ExerciseDetailPageProps {
  exerciseId: string
}

// The route (router.tsx) reads $exerciseId and passes it in, so this page renders under any router.
export function ExerciseDetailPage({ exerciseId }: ExerciseDetailPageProps) {
  const { data, isError, isPending } = useQuery(exerciseQueryOptions(exerciseId))

  return (
    <main className="mx-auto max-w-3xl p-4 sm:p-8">
      <Link
        to="/exercises"
        className="mb-4 inline-block text-blue-800 underline hover:text-blue-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
      >
        Back to exercises
      </Link>
      {isPending ? (
        <p role="status">Loading exercise...</p>
      ) : isError ? (
        <p role="alert" className="text-red-700">
          Could not load this exercise. Try again later.
        </p>
      ) : data === null ? (
        <h1 className="text-2xl font-semibold">Exercise not found</h1>
      ) : (
        <ExerciseDetails exercise={data} />
      )}
    </main>
  )
}
