<!-- frozen: 20261120-0335-foundation, Gate 2 -->

# Health page (client UI contract)

Implemented by T4 (`src/DMFitness.Client`), consumed by T5 (Playwright e2e). Declarations only.

## Route

- Path `/`. It is the only route this session. The router is TanStack Router, with code-based
  routes.
- Rendered component: `HealthPage`, a named export of `src/DMFitness.Client/src/pages/HealthPage.tsx`.

## Data

- One request: `GET {VITE_API_BASE_URL}/health`, where `VITE_API_BASE_URL` resolves to
  `http://localhost:5080` in the `development` mode. Issued once on mount through TanStack Query, by
  `useQuery(healthQueryOptions())`. `healthQueryOptions()` is exported from
  `src/DMFitness.Client/src/api/healthQueries.ts`, built with `queryOptions()`, with query key
  `['health']` and a `queryFn` calling `healthApi.get()` in `src/DMFitness.Client/src/api/healthApi.ts`
  (amended A2, E2 F1).
- Response type `HealthResponse`, declared once in `src/DMFitness.Client/src/types/health.ts` (T4-owned)
  and imported from there by any consumer, T5 included:
  - `HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'`
  - `HealthCheck = { name: string; status: HealthStatus }`
  - `HealthResponse = { status: HealthStatus; checks: HealthCheck[] }`
- Success is a 2xx response; any non-2xx status or network failure is an error (see
  `health-api.openapi.yaml`). The page does not retry more than once before showing the error state.

## Accessible structure

All three states render inside one `main` landmark containing a level-1 heading with the exact text
`API health`.

| State | What is on screen | Locator a consumer may rely on |
|---|---|---|
| Loading | Text `Checking API health...` (three ASCII full stops) | `getByRole('status')` has that text |
| Success | The response's `status` string, verbatim, with no other text | `getByRole('status')` has exact text equal to `status` |
| Error | Text beginning `Could not reach the API` | `getByRole('alert')` contains `Could not reach the API`; no `status` role is present |

Exactly one element with role `status` exists in the loading and success states. Text is the carrier
of meaning in every state; colour is never the only one.
