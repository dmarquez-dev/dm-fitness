// Each vocabulary is in the display order of its options, in the catalog's filters and in the
// exercise form.
export const EXERCISE_MUSCLES = [
  'abdominals', 'abductors', 'adductors', 'biceps', 'calves', 'chest', 'forearms', 'glutes',
  'hamstrings', 'lats', 'lower back', 'middle back', 'neck', 'quadriceps', 'shoulders', 'traps',
  'triceps',
] as const

// The list's source filter values; absent means catalog and mine together.
export const EXERCISE_SOURCES = ['catalog', 'mine'] as const

export type ExerciseSource = (typeof EXERCISE_SOURCES)[number]

// The server's limits on a custom exercise, repeated here because the client cannot import them.
export const EXERCISE_NAME_MAX_LENGTH = 100
export const EXERCISE_INSTRUCTIONS_MAX_COUNT = 30
export const EXERCISE_INSTRUCTION_MAX_LENGTH = 1000

export type ExerciseSummary = {
  id: string
  name: string
  primaryMuscles: string[]
  isCustom: boolean
}

export type ExercisePage = { items: ExerciseSummary[]; page: number; pageSize: number; totalCount: number }

export type Exercise = {
  id: string
  name: string
  primaryMuscles: string[]
  secondaryMuscles: string[]
  instructions: string[]
  isCustom: boolean
}

export type ExerciseListParams = {
  search?: string
  muscle?: string
  source?: ExerciseSource
  page?: number
  pageSize?: number
}

// The body of a create or update. An empty list is [], never ''.
export type ExerciseInput = {
  name: string
  primaryMuscles: string[]
  secondaryMuscles: string[]
  instructions: string[]
}
