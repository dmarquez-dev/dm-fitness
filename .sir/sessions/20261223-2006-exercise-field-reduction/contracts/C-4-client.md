<!-- frozen: 20261223-2006-exercise-field-reduction, Gate 2 -->

# C-4 Client types, API module and exercise screens

Producer: T4 (`src/DMFitness.Client/src/...` exercise files). Consumers: T5 (Playwright specs, which import `src/types/exercise.ts`), T6 (README manual check).

Declarations only. Each declaration lives in the file named beside it; e2e specs import it from there and never re-declare it.

## Types — `src/DMFitness.Client/src/types/exercise.ts`

```ts
export type ExerciseSummary = { id: string; name: string; primaryMuscles: string[]; isCustom: boolean }
export type Exercise = { id: string; name: string; primaryMuscles: string[]; secondaryMuscles: string[]; instructions: string[]; isCustom: boolean }
export type ExerciseInput = { name: string; primaryMuscles: string[]; secondaryMuscles: string[]; instructions: string[] }
export type ExerciseListParams = { search?: string; muscle?: string; source?: ExerciseSource; page?: number; pageSize?: number }
```

Each type is its current declaration with the five members removed; member types and optionality of the remaining members are unchanged. `EXERCISE_MUSCLES`, `EXERCISE_SOURCES`, the name, instruction-count and instruction-length limits, `ExercisePage` and `ExerciseSource` are unchanged. `EXERCISE_EQUIPMENT`, `EXERCISE_LEVELS`, `EXERCISE_CATEGORIES`, `EXERCISE_FORCES`, `EXERCISE_MECHANICS` do not exist.

## API module — `src/DMFitness.Client/src/api/exerciseApi.ts`

- List query string keys, in this order, each only when set: `search`, `muscle`, `source`, `page`, `pageSize`.
- `createExercise` / `updateExercise` send an `ExerciseInput` body as JSON: exactly the four keys.

## Router search — `validateExercisesSearch` in `src/DMFitness.Client/src/pages/ExercisesPage.tsx`

Keeps `search`, `muscle`, `source`, `page` with their current rules; every other key, including `equipment`, `level`, `category`, is dropped and never sent to the API.

## Screens

- **Exercises list** (`/exercises`): controls are the search box, the **Source** select and the **Muscle** select (each select starting at **Any** / **All** as now). A list item shows the exercise name and, for a custom exercise, the **Custom** marker; nothing else.
- **Exercise detail** (`/exercises/$exerciseId`): the name as the level-1 heading, the Custom marker and owner actions as now, then **Primary muscles**, **Secondary muscles** (only when non-empty) and **Instructions** (only when non-empty). No Level, Category, Equipment, Force or Mechanic term or value.
- **Exercise form** (create and edit): controls **Name**, **Primary muscles**, **Secondary muscles**, **Instructions**, in that order; on a rejected save, focus moves to the first failing field in that order. Name is the only required field.

## Error cases

- A 400 ValidationProblem key from C-1 is shown under its field; any other key in the form-level alert — unchanged.
- 404, 409 and network failures — unchanged.
