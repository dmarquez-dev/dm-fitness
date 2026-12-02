<!-- frozen: 20261202-0008-dm-auth-sso, Gate 2 -->

# Header, account page and routes (client UI contract)

Implemented by T4 (`src/DMFitness.Client`) on top of `client-auth.md`. Consumed by T5 (Playwright) and
T6 (README manual check). Declarations only. The foundation's `health-page.md` still governs `/`.

## Routes (TanStack Router, code-based, `src/DMFitness.Client/src/router.tsx`)

| Path | Page | Access |
|---|---|---|
| `/` | `HealthPage` (unchanged) | public: renders whether signed in or not |
| `/account` | `AccountPage`, named export of `src/DMFitness.Client/src/pages/AccountPage.tsx` | wrapped in `RequireAuth` |

`AuthProvider` is mounted once, inside `QueryClientProvider`, above every route, so the header and the
guard share one `['auth','me']` query.

## Header (every route)

`AppHeader`, named export of `src/DMFitness.Client/src/components/AppHeader.tsx`, rendered by the root
route above the page's `main`. It is a `header` element (role `banner`) and contains no element with role
`status` or `alert` except the sign-out failure message below.

| `useAuth().status` | Header shows |
|---|---|
| `loading` | no sign-in or sign-out control |
| `signedOut` or `error` | a `button` with accessible name exactly `Sign in` |
| `signedIn` | the user's display name (`name`, else `email`, else `sub`) as text, and a `button` with accessible name exactly `Sign out` |

- **Sign in** calls `signIn()` with no argument, so the browser goes to
  `{VITE_API_BASE_URL}/api/auth/login?returnUrl=<encoded current URL>`.
- **Sign out** first navigates the SPA to `/`, then awaits `signOut()`; on success the header shows
  **Sign in** and no sign-in is started. On failure the header shows an element with role `alert`
  containing `Could not sign out` and keeps showing the user's name and **Sign out**.
- Both controls are native `<button type="button">` elements, keyboard operable, with a visible focus
  indicator on keyboard focus and a rendered box at least 24 by 24 CSS px (WCAG 2.2 SC 2.5.8).
- At a 320 px wide viewport the page has no horizontal scroll in either state.

## Account page (`/account`, signed in)

Inside one `main` landmark: a level-1 heading with exact text `Account`, then the labels `Name` and
`Email`, each followed by the user's value, or `Not provided` when the value is null.
