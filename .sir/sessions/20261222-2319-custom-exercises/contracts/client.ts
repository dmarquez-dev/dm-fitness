// frozen: 20261222-2319-custom-exercises, Gate 2
//
// Client declarations T5 ships in the source files named below and T6 imports from those files
// (never from this contract). Declarations only. The HTTP shapes behind them are http-api.yaml.

// ---- src/DMFitness.Client/src/types/exercise.ts --------------------------------------------
// The client's only declaration of the vocabularies and limits. The four existing constants keep
// their values and order; FORCES and MECHANICS are new. Every value matches the seed file
// src/DMFitness.Infrastructure/Persistence/Seed/exercises.json (876 records).

export declare const EXERCISE_MUSCLES: readonly [
  'abdominals', 'abductors', 'adductors', 'biceps', 'calves', 'chest', 'forearms', 'glutes',
  'hamstrings', 'lats', 'lower back', 'middle back', 'neck', 'quadriceps', 'shoulders', 'traps',
  'triceps',
]
export declare const EXERCISE_EQUIPMENT: readonly [
  'bands', 'barbell', 'body only', 'cable', 'dumbbell', 'e-z curl bar', 'exercise ball',
  'foam roll', 'kettlebells', 'machine', 'medicine ball', 'other',
]
export declare const EXERCISE_LEVELS: readonly ['beginner', 'intermediate', 'expert']
export declare const EXERCISE_CATEGORIES: readonly [
  'cardio', 'olympic weightlifting', 'plyometrics', 'powerlifting', 'strength', 'stretching',
  'strongman',
]
export declare const EXERCISE_FORCES: readonly ['pull', 'push', 'static']
export declare const EXERCISE_MECHANICS: readonly ['compound', 'isolation']

// The list's source filter values; absent means catalog and mine together.
export declare const EXERCISE_SOURCES: readonly ['catalog', 'mine']
export type ExerciseSource = (typeof EXERCISE_SOURCES)[number]

// The server's limits (ExercisePolicy), repeated here because the client cannot import C#.
export declare const EXERCISE_NAME_MAX_LENGTH: 100
export declare const EXERCISE_INSTRUCTIONS_MAX_COUNT: 30
export declare const EXERCISE_INSTRUCTION_MAX_LENGTH: 1000

export type ExerciseSummary = {
  id: string
  name: string
  level: string
  category: string
  equipment: string | null
  primaryMuscles: string[]
  isCustom: boolean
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
  isCustom: boolean
}

export type ExerciseListParams = {
  search?: string
  muscle?: string
  equipment?: string
  level?: string
  category?: string
  source?: ExerciseSource
  page?: number
  pageSize?: number
}

// The body of POST and PUT. The form sends null for an optional field left empty, and [] for an
// empty list; it never sends ''.
export type ExerciseInput = {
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

// ---- src/DMFitness.Client/src/api/client.ts (unchanged declarations T6 reads) ------------------

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}

export declare class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null
  constructor(status: number, problem: ProblemDetails | null)
}

// ---- src/DMFitness.Client/src/api/exerciseApi.ts ---------------------------------------------
// Every function rejects with ApiError(status, problem) on a non-2xx answer, except get, which
// resolves null on 404 as today. Every non-GET request carries X-Requested-With: XMLHttpRequest
// (added by apiClient). Ids are passed through encodeURIComponent.
//   list:   GET /api/exercises with the defined, non-blank params in the order
//           search, muscle, equipment, level, category, source, page, pageSize.
//   get:    GET /api/exercises/{id}; 404 resolves null.
//   create: POST /api/exercises with the input as the JSON body; resolves the 201 body.
//   update: PUT /api/exercises/{id} with the input as the JSON body; resolves the 200 body.
//           404 rejects (it is not turned into null).
//   remove: DELETE /api/exercises/{id}; resolves undefined on 204.

export declare const exerciseApi: {
  list: (params: ExerciseListParams) => Promise<ExercisePage>
  get: (id: string) => Promise<Exercise | null>
  create: (input: ExerciseInput) => Promise<Exercise>
  update: (id: string, input: ExerciseInput) => Promise<Exercise>
  remove: (id: string) => Promise<void>
}

// ---- src/DMFitness.Client/src/api/exerciseQueries.ts -----------------------------------------
// exerciseListQueryOptions(params) and exerciseQueryOptions(id) keep their keys,
// ['exercises', 'list', params] and ['exercises', id]. The prefix below is what a successful
// create, update or delete invalidates, so every list and detail refetches.

export declare const exercisesQueryKey: readonly ['exercises']
