// Each vocabulary is in the display order of its options, in the catalog's filters and in the
// exercise form.
export const EXERCISE_MUSCLES = [
  'abdominals', 'abductors', 'adductors', 'biceps', 'calves', 'chest', 'forearms', 'glutes',
  'hamstrings', 'lats', 'lower back', 'middle back', 'neck', 'quadriceps', 'shoulders', 'traps',
  'triceps',
] as const

export const EXERCISE_EQUIPMENT = [
  'bands', 'barbell', 'body only', 'cable', 'dumbbell', 'e-z curl bar', 'exercise ball',
  'foam roll', 'kettlebells', 'machine', 'medicine ball', 'other',
] as const

export const EXERCISE_LEVELS = ['beginner', 'intermediate', 'expert'] as const

export const EXERCISE_CATEGORIES = [
  'cardio', 'olympic weightlifting', 'plyometrics', 'powerlifting', 'strength', 'stretching',
  'strongman',
] as const

export const EXERCISE_FORCES = ['pull', 'push', 'static'] as const

export const EXERCISE_MECHANICS = ['compound', 'isolation'] as const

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

// The body of a create or update. An optional field left empty is null, and an empty list is [];
// neither is ever ''.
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
