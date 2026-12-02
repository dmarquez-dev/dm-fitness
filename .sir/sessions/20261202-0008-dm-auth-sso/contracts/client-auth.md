<!-- frozen: 20261202-0008-dm-auth-sso, Gate 2 -->

# Client auth module (TypeScript contract)

Declared and implemented by T3 (`src/DMFitness.Client`). Consumed by T4 (header, account page, router,
and their Vitest tests, which mock `authApi` and `navigateTo`) and T5 (Playwright, which imports the
`CurrentUser` type for stub bodies). Declarations only. Every name below is declared once, in the
T3-owned file named for it; consumers import it from there and never re-declare it.

## Types: `src/DMFitness.Client/src/types/auth.ts`

```ts
export type CurrentUser = { sub: string; name: string | null; email: string | null }
```

Mirrors `CurrentUser` in `auth-api.openapi.yaml`.

## Fetch wrapper: `src/DMFitness.Client/src/api/client.ts`

Exports unchanged in name and type (`ProblemDetails`, `ApiError`, `apiClient` with `get`, `post`,
`patch`, `delete`). Behaviour added: every `fetch` call passes `credentials: 'include'`; every
non-`GET` call sends header `X-CSRF: 1` (alongside `Content-Type: application/json` when there is a
body). `client.ts` remains the only module that calls `fetch`.

## Resource module: `src/DMFitness.Client/src/api/authApi.ts`

```ts
export const authApi: {
  me: () => Promise<CurrentUser | null>   // GET /api/auth/me; 200 -> body; 401 -> null; any other non-2xx -> rejects with ApiError; network failure -> rejects
  logout: () => Promise<void>             // POST /api/auth/logout (X-CSRF added by the wrapper); 204 -> resolves; non-2xx -> rejects with ApiError
  loginUrl: (returnUrl: string) => string // `${VITE_API_BASE_URL}/api/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`; performs no request
}
```

## Browser navigation seam: `src/DMFitness.Client/src/auth/browserNavigation.ts`

```ts
export function navigateTo(url: string): void // window.location.assign(url)
```

The only place the auth module leaves the SPA. Vitest tests replace it with
`vi.mock('../auth/browserNavigation')` (path relative to the test file) and assert the URL it was called with.

## Provider and hook

- `src/DMFitness.Client/src/auth/AuthProvider.tsx`: `export function AuthProvider({ children }: { children: ReactNode })`.
  Must sit inside a `QueryClientProvider`. Reads the current user through TanStack Query under the query key `['auth', 'me']`, whose
  `queryFn` calls `authApi.me()` (how the query options are built is T3's own choice and not part of
  this contract; Gate 2 Q2b). The React
  context object it provides is not exported from `src/auth/` for use elsewhere: components read auth
  state only through `useAuth` (frontend-conventions.md section 2, Auth state rules).
- `src/DMFitness.Client/src/auth/useAuth.ts`:

```ts
export type AuthStatus = 'loading' | 'signedIn' | 'signedOut' | 'error'
export function useAuth(): {
  status: AuthStatus            // loading: query pending; signedIn: data is a CurrentUser; signedOut: data is null (a 401); error: the query failed for any other reason
  user: CurrentUser | null      // non-null exactly when status is 'signedIn'
  signIn: (returnUrl?: string) => void  // navigateTo(authApi.loginUrl(returnUrl ?? window.location.href))
  signOut: () => Promise<void>  // await authApi.logout(); then sets ['auth','me'] query data to null (status becomes 'signedOut'); on rejection, state is unchanged and the promise rejects with the same error
}
```

Error case: `useAuth()` called outside `AuthProvider` throws an `Error` whose message contains `AuthProvider`.

## Route guard: `src/DMFitness.Client/src/auth/RequireAuth.tsx`

`export function RequireAuth({ children }: { children: ReactNode })`

| `status` | Renders | Side effect |
|---|---|---|
| `signedIn` | `children` | none |
| `loading` | text `Checking your sign-in...` | none |
| `signedOut` | text `Redirecting to sign-in...` | calls `signIn(window.location.href)` once, from an effect, not during render |
| `error` | an element with role `alert` containing `Could not check your sign-in` | none |

Page components never check auth themselves; T4 wraps the `/account` route's page in `RequireAuth`.

## Test helper: `src/DMFitness.Client/src/test/renderWithProviders.tsx`

Signature unchanged: `renderWithProviders(ui: ReactNode, { initialEntries?, ...RenderOptions })`. It
does not add `AuthProvider`; a test that needs auth state renders
`<AuthProvider>{ui}</AuthProvider>` through it, with `../api/authApi` mocked.
