import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import type { UserSettingsInput, WeightUnit } from '../types/settings'
import { settingsApi } from '../api/settingsApi'
import { settingsQueryKey, settingsQueryOptions } from '../api/settingsQueries'
import { useAuth } from '../auth/useAuth'
import { WeightUnitFieldset } from '../components/WeightUnitFieldset'

const notProvided = 'Not provided'

// Rendered only behind RequireAuth (see router.tsx), so the user is present here.
export function AccountPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const settings = useQuery(settingsQueryOptions())

  const save = useMutation({
    mutationFn: (input: UserSettingsInput) => settingsApi.update(input),
    // The PUT answers the settings now saved, which become the query's data without a refetch.
    onSuccess: (saved) => {
      queryClient.setQueryData(settingsQueryKey, saved)
    },
  })

  // One save at a time: a choice made while a save is in flight sends nothing.
  function handleUnitChange(unit: WeightUnit) {
    if (save.isPending) return
    save.mutate({ weightUnit: unit })
  }

  return (
    <main className="mx-auto max-w-xl p-8">
      <h1 className="mb-4 text-2xl font-semibold">Account</h1>
      <dl>
        <dt className="font-medium text-slate-600">Name</dt>
        <dd className="mb-3 wrap-anywhere">{user?.name ?? notProvided}</dd>
        <dt className="font-medium text-slate-600">Email</dt>
        <dd className="wrap-anywhere">{user?.email ?? notProvided}</dd>
      </dl>
      {settings.isPending ? (
        <p role="status" className="mt-6">
          Loading settings...
        </p>
      ) : settings.isError ? (
        <p role="alert" className="mt-6 text-red-700">
          Could not load your settings. Try again later.
        </p>
      ) : (
        <div className="mt-6 flex flex-col gap-3">
          {/* While a save is in flight its choice shows checked; otherwise the saved unit does, so a
              failed save leaves the unit saved before it checked. */}
          <WeightUnitFieldset
            value={save.isPending ? save.variables.weightUnit : settings.data.weightUnit}
            onChange={handleUnitChange}
          />
          {/* Always rendered, so the live region exists before its text changes. */}
          <p role="status">{save.isSuccess ? 'Weight unit saved.' : ''}</p>
          {save.isError ? (
            <p role="alert" className="text-red-700">
              Could not save your weight unit. Try again later.
            </p>
          ) : null}
        </div>
      )}
    </main>
  )
}
