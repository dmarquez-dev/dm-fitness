import { useQuery } from '@tanstack/react-query'

import { healthQueryOptions } from '../api/healthQueries'

export function HealthPage() {
  const { data, isError, isPending } = useQuery(healthQueryOptions())

  return (
    <main className="mx-auto max-w-xl p-8">
      <h1 className="mb-4 text-2xl font-semibold">API health</h1>
      {isPending ? (
        <p role="status">Checking API health...</p>
      ) : isError ? (
        <p role="alert" className="text-red-700">
          Could not reach the API. Check that it is running and try again.
        </p>
      ) : (
        <p role="status" className="text-lg font-medium">
          {data.status}
        </p>
      )}
    </main>
  )
}
