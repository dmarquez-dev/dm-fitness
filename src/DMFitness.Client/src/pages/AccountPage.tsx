import { useAuth } from '../auth/useAuth'

const notProvided = 'Not provided'

// Rendered only behind RequireAuth (see router.tsx), so the user is present here.
export function AccountPage() {
  const { user } = useAuth()

  return (
    <main className="mx-auto max-w-xl p-8">
      <h1 className="mb-4 text-2xl font-semibold">Account</h1>
      <dl>
        <dt className="font-medium text-slate-600">Name</dt>
        <dd className="mb-3 wrap-anywhere">{user?.name ?? notProvided}</dd>
        <dt className="font-medium text-slate-600">Email</dt>
        <dd className="wrap-anywhere">{user?.email ?? notProvided}</dd>
      </dl>
    </main>
  )
}
