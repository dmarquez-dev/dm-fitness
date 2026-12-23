import { useNavigate } from '@tanstack/react-router'

import { useMutation, useQueryClient } from '@tanstack/react-query'

import type { ExerciseInput } from '../types/exercise'
import { exerciseApi } from '../api/exerciseApi'
import { exercisesQueryKey } from '../api/exerciseQueries'
import { ExerciseForm } from '../components/ExerciseForm'

export function ExerciseCreatePage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const creation = useMutation({
    mutationFn: (input: ExerciseInput) => exerciseApi.create(input),
    onSuccess: async (saved) => {
      void queryClient.invalidateQueries({ queryKey: exercisesQueryKey })
      await navigate({ to: '/exercises/$exerciseId', params: { exerciseId: saved.id } })
    },
  })

  return (
    <main className="mx-auto max-w-3xl p-4 sm:p-8">
      <h1 className="mb-6 text-2xl font-semibold">New exercise</h1>
      <ExerciseForm onSave={creation.mutateAsync} />
    </main>
  )
}
