<!-- frozen: 20261223-2006-exercise-field-reduction, Gate 2 -->

# C-1 Exercise HTTP API

Producer: T1 (`src/DMFitness.Web/Features/Exercises/**`, `src/DMFitness.Application/Features/Exercises/**`).
Consumers: T3 (integration tests), T4 (client types and API module), T5 (e2e stubs).

Declarations only. Every path is under `/api/exercises`; authentication, anti-forgery and the 401 responses are unchanged.

## Exercise attributes

An exercise carries exactly these attributes: `name`, `primaryMuscles`, `secondaryMuscles`, `instructions`.
The attributes `level`, `category`, `force`, `mechanic` and `equipment` do not exist in any request, response or OpenAPI schema.

## Operations

| Operation id | Method and path | Success | Errors |
|---|---|---|---|
| `listExercises` | `GET /api/exercises` | 200 `ExercisePage` | 400 ValidationProblem |
| `createExercise` | `POST /api/exercises` | 201 `Exercise`, `Location` header | 400 ValidationProblem, 409 |
| `getExercise` | `GET /api/exercises/{id}` | 200 `Exercise` | 404 |
| `updateExercise` | `PUT /api/exercises/{id}` | 200 `Exercise` | 400 ValidationProblem, 404, 409 |
| `deleteExercise` | `DELETE /api/exercises/{id}` | 204 | 404 |

## `listExercises` query parameters

Exactly: `search`, `muscle`, `source`, `page`, `pageSize` — with their current meanings, defaults and 400 rules.

- `muscle` filters on primary muscles, as now.
- A request carrying `equipment`, `level` or `category` is answered as if those parameters were absent: they are not bound, not validated, and never produce 400.
- The OpenAPI document lists exactly those five query parameters for `listExercises`.

## Response bodies (JSON, camelCase)

```
ExerciseSummary = { id: uuid, name: string, primaryMuscles: string[], isCustom: boolean }
Exercise        = { id: uuid, name: string, primaryMuscles: string[], secondaryMuscles: string[], instructions: string[], isCustom: boolean }
ExercisePage    = { items: ExerciseSummary[], page: number, pageSize: number, totalCount: number }   // unchanged apart from items
```

The member sets above are exact: no other member is serialised.

## Request body (`createExercise`, `updateExercise`)

```
ExerciseRequest = { name?: string | null, primaryMuscles?: string[] | null, secondaryMuscles?: string[] | null, instructions?: string[] | null }
```

- `name` is the only required attribute. An absent or null list is stored as an empty list.
- A body member not declared above (including `level`, `category`, `force`, `mechanic`, `equipment`) is ignored, never 400.

## Error cases

- 400 ValidationProblem `errors` keys are drawn only from: `name`, `primaryMuscles`, `secondaryMuscles`, `instructions` (bodies) and `search`, `source`, `page`, `pageSize` (list). Rules per key are unchanged: name required, at most 100 characters trimmed; muscles drawn from the 17-entry muscle vocabulary; at most 30 instructions of at most 1000 characters.
- 404: unknown id, or another user's custom exercise — unchanged.
- 409: duplicate trimmed name for the owner — unchanged.
- Updating a catalog exercise — unchanged.
