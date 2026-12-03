// The four vocabularies are the display order of the catalog's filter options.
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
