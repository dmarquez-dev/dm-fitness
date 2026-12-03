<!-- frozen: 20261202-2126-exercise-catalog, Gate 2 -->

# Client exercise catalog: data module and screens (TypeScript and UI contract)

Two parts. **Data** is declared and implemented by T5 and consumed by T6 (screens and their Vitest
tests, which mock `exerciseApi`) and T7 (Playwright, which imports the types for stub bodies).
**Screens** are implemented by T6 and consumed by T7 (locators, URLs) and T8 (README manual check).
Declarations only. Every name below is declared once, in the file named for it; consumers import it
from there and never re-declare it. `exercises-api.openapi.yaml` governs the HTTP shapes these mirror.

## Data

### Types and vocabularies: `src/DMFitness.Client/src/types/exercise.ts`

```ts
export const EXERCISE_MUSCLES: readonly [
  'abdominals', 'abductors', 'adductors', 'biceps', 'calves', 'chest', 'forearms', 'glutes',
  'hamstrings', 'lats', 'lower back', 'middle back', 'neck', 'quadriceps', 'shoulders', 'traps',
  'triceps',
]
export const EXERCISE_EQUIPMENT: readonly [
  'bands', 'barbell', 'body only', 'cable', 'dumbbell', 'e-z curl bar', 'exercise ball',
  'foam roll', 'kettlebells', 'machine', 'medicine ball', 'other',
]
export const EXERCISE_LEVELS: readonly ['beginner', 'intermediate', 'expert']
export const EXERCISE_CATEGORIES: readonly [
  'cardio', 'olympic weightlifting', 'plyometrics', 'powerlifting', 'strength', 'stretching',
  'strongman',
]

export type ExerciseSummary = {
  id: string
  name: string
  level: string
  category: string
  equipment: string | null
  primaryMuscles: string[]
}

export type ExercisePage = { items: ExerciseSummary[]; page: number; pageSize: number; totalCount: number }

export type Exercise = {
  id: string
  name: string
  force: string | null
  level: string
  mechanic: string | null
  equipment: string | null
  primaryMuscles: string[]
  secondaryMuscles: string[]
  instructions: string[]
  category: string
}

export type ExerciseListParams = {
  search?: string
  muscle?: string
  equipment?: string
  level?: string
  category?: string
  page?: number
  pageSize?: number
}
```

The four arrays are the display order of the filter options, and are exactly the values the seed
holds for `primaryMuscles`, `equipment`, `level` and `category` (17, 12, 3 and 7 values).

### Resource module: `src/DMFitness.Client/src/api/exerciseApi.ts`

```ts
export const exerciseApi: {
  // GET /api/exercises with a query string built from params: only keys whose value is defined and,
  // for strings, non-empty after trimming; in the order search, muscle, equipment, level, category,
  // page, pageSize; values URL-encoded (URLSearchParams). No params -> exactly '/api/exercises'.
  // 200 -> body. Any non-2xx -> rejects with ApiError (400 carries the ProblemDetails `errors`).
  list: (params: ExerciseListParams) => Promise<ExercisePage>
  // GET /api/exercises/{encodeURIComponent(id)}. 200 -> body. 404 -> resolves null.
  // Any other non-2xx -> rejects with ApiError. Network failure -> rejects.
  get: (id: string) => Promise<Exercise | null>
}
```

It calls `apiClient` from `src/api/client.ts` (unchanged), never `fetch`.

### Query options: `src/DMFitness.Client/src/api/exerciseQueries.ts`

```ts
export const exerciseListQueryOptions: (params: ExerciseListParams) => /* queryOptions */ {
  queryKey: ['exercises', 'list', ExerciseListParams]   // params as given
  queryFn: () => Promise<ExercisePage>                  // exerciseApi.list(params)
}
export const exerciseQueryOptions: (id: string) => /* queryOptions */ {
  queryKey: ['exercises', string]                       // ['exercises', id]
  queryFn: () => Promise<Exercise | null>               // exerciseApi.get(id)
}
```

Both are built with TanStack Query's `queryOptions()`.

## Screens

### Routes (code-based, `src/DMFitness.Client/src/router.tsx`)

| Path | Page | Access |
|---|---|---|
| `/exercises` | `ExercisesPage`, named export of `src/DMFitness.Client/src/pages/ExercisesPage.tsx` | wrapped in `RequireAuth` |
| `/exercises/$exerciseId` | `ExerciseDetailPage`, named export of `src/DMFitness.Client/src/pages/ExerciseDetailPage.tsx` | wrapped in `RequireAuth` |

`/` and `/account` are unchanged. The catalog's search, filter and page state lives in the URL's
search params, named as the API's query parameters (`search`, `muscle`, `equipment`, `level`,
`category`, `page`); an absent param means no filter (page 1). The page size is 20. Loading
`/exercises?search=curl&level=beginner` directly shows that filtered list with the controls showing
those values; navigating back from a detail page restores the list it came from.

### Header

`AppHeader` (role `banner`) gains a `nav` landmark with accessible name `Main`, holding a link with
accessible name exactly `Exercises` to `/exercises`, rendered only when `useAuth().status` is
`signedIn`. Every other header behaviour is unchanged.

### Catalog (`/exercises`, signed in)

Inside one `main` landmark:

- a level-1 heading with exact text `Exercises`;
- a form with role `search` holding a text input (type `search`) with accessible name exactly
  `Search exercises` and a submit `button` with accessible name exactly `Search`. Submitting (Enter in
  the input, or the button) applies the trimmed text as `search` and resets to page 1. Typing alone
  sends no request;
- four native `select` elements with accessible names exactly `Muscle`, `Equipment`, `Level` and
  `Category`, each with a first option `Any` (value empty) followed by its vocabulary from
  `types/exercise.ts` in that order. Changing one applies it at once and resets to page 1;
- a status line with role `status` stating the total, e.g. `876 exercises` (`1 exercise` when one);
- the results as a list (`ul`/`ol`) whose items each hold one link whose accessible name is exactly
  the exercise's name, to `/exercises/<id>`, with the level and category shown as text;
- `button`s with accessible names exactly `Previous page` and `Next page`, disabled (native
  `disabled`) on the first and last page respectively;
- states: while the first page loads, an element with role `status` containing `Loading exercises`;
  on a failed request an element with role `alert` containing `Could not load exercises`; when
  `totalCount` is 0, text `No exercises match` (the controls stay usable).

### Detail (`/exercises/$exerciseId`, signed in)

Inside one `main` landmark: a link with accessible name exactly `Back to exercises`; a level-1 heading
whose text is exactly the exercise's name; the level, category, and, when not null, the equipment,
force and mechanic, each with a visible label; headed lists `Primary muscles`, `Secondary muscles`
(omitted when empty) and `Instructions` (an `ol`, in order; omitted when empty). A null field is
never rendered as the text `null`. States: loading -> role `status` containing `Loading exercise`;
`exerciseApi.get` resolved `null` -> a level-1 heading `Exercise not found` and the back link; failed
request -> role `alert` containing `Could not load this exercise`.

### Accessibility and layout (both screens)

Every control is a native interactive element with an accessible name, reachable and operable with
the keyboard alone in document order, with a visible focus indicator (`focus-visible` outline). At a
320 CSS px wide viewport (WCAG 2.2 SC 1.4.10 Reflow) neither screen scrolls horizontally, with the longest seed name
(`Lying Close-Grip Barbell Triceps Extension Behind The Head`) in the list and a long instruction
(744 characters) on the detail page. Tailwind utility classes only; no inline `style`.
