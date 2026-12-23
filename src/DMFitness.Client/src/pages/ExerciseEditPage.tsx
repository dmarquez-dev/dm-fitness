import { useNavigate } from '@tanstack/react-router'

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import type { ExerciseInput } from '../types/exercise'
import { exerciseApi } from '../api/exerciseApi'
import { exerciseQueryOptions, exercisesQueryKey } from '../api/exerciseQueries'
import { ExerciseForm } from '../components/ExerciseForm'

interface ExerciseEditPageProps {
  exerciseId: string
}

// The route (router.tsx) reads $exerciseId and passes it in. Only a custom exercise can be edited:
// a catalog one, like a missing one, reads as not found.
export function ExerciseEditPage({ exerciseId }: ExerciseEditPageProps) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { data, isError, isPending } = useQuery(exerciseQueryOptions(exerciseId))

  const update = useMutation({
    mutationFn: (input: ExerciseInput) => exerciseApi.update(exerciseId, input),
    onSuccess: async (saved) => {
      void queryClient.invalidateQueries({ queryKey: exercisesQueryKey })
      await navigate({ to: '/exercises/$exerciseId', params: { exerciseId: saved.id } })
    },
  })

  return (
    <main className="mx-auto max-w-3xl p-4 sm:p-8">
      {isPending ? (
        <p role="status">Loading exercise...</p>
      ) : isError ? (
        <p role="alert" className="text-red-700">
          Could not load this exercise. Try again later.
        </p>
      ) : data === null || !data.isCustom ? (
        <h1 className="text-2xl font-semibold">Exercise not found</h1>
      ) : (
        <>
          <h1 className="mb-6 text-2xl font-semibold">Edit exercise</h1>
          <ExerciseForm exercise={data} onSave={update.mutateAsync} />
        </>
      )}
    </main>
  )
}
