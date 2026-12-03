import { useNavigate, useSearch } from '@tanstack/react-router'

import { keepPreviousData, useQuery } from '@tanstack/react-query'

import {
  EXERCISE_CATEGORIES,
  EXERCISE_EQUIPMENT,
  EXERCISE_LEVELS,
  EXERCISE_MUSCLES,
  type ExerciseListParams,
} from '../types/exercise'
import { exerciseListQueryOptions } from '../api/exerciseQueries'
import { ExerciseFilterSelect } from '../components/ExerciseFilterSelect'
import { ExerciseList } from '../components/ExerciseList'
import { ExercisePager } from '../components/ExercisePager'
import { ExerciseSearchForm } from '../components/ExerciseSearchForm'

const PAGE_SIZE = 20

// The catalog's URL search params, named as the API's query parameters; an absent one means no filter
// (and page 1). pageSize is fixed by the screen, so it never appears in the URL.
export type ExercisesSearch = Omit<ExerciseListParams, 'pageSize'>

type FilterKey = 'muscle' | 'equipment' | 'level' | 'category'

const FILTERS: readonly { key: FilterKey; label: string; options: readonly string[] }[] = [
  { key: 'muscle', label: 'Muscle', options: EXERCISE_MUSCLES },
  { key: 'equipment', label: 'Equipment', options: EXERCISE_EQUIPMENT },
  { key: 'level', label: 'Level', options: EXERCISE_LEVELS },
  { key: 'category', label: 'Category', options: EXERCISE_CATEGORIES },
]

function searchText(value: unknown): string | undefined {
  // The router's default parser turns ?search=123 into a number, so numbers are read back as text.
  const text = typeof value === 'number' ? String(value) : value
  if (typeof text !== 'string') return undefined
  const trimmed = text.trim()
  return trimmed === '' ? undefined : trimmed
}

function filterValue(value: unknown, options: readonly string[]): string | undefined {
  return typeof value === 'string' && options.includes(value) ? value : undefined
}

function pageNumber(value: unknown): number | undefined {
  const page = typeof value === 'string' ? Number(value) : value
  return typeof page === 'number' && Number.isInteger(page) && page > 1 ? page : undefined
}

// Keeps only well-formed params: trimmed non-empty text, filter values from their vocabulary, and a
// whole page above 1. Anything else is dropped, which reads as no filter.
export function validateExercisesSearch(raw: Record<string, unknown>): ExercisesSearch {
  const search: ExercisesSearch = {}
  const text = searchText(raw.search)
  if (text !== undefined) search.search = text
  for (const { key, options } of FILTERS) {
    const value = filterValue(raw[key], options)
    if (value !== undefined) search[key] = value
  }
  const page = pageNumber(raw.page)
  if (page !== undefined) search.page = page
  return search
}

function totalLabel(count: number): string {
  return count === 1 ? '1 exercise' : `${count} exercises`
}

export function ExercisesPage() {
  const search = validateExercisesSearch(useSearch({ strict: false }))
  const navigate = useNavigate()
  const page = search.page ?? 1

  // Previous results stay on screen while the next page or filter loads, so the controls never vanish.
  const { data, isError, isPending } = useQuery({
    ...exerciseListQueryOptions({ ...search, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  })

  function apply(next: ExercisesSearch) {
    void navigate({ to: '/exercises', search: validateExercisesSearch(next) })
  }

  const pageCount = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1

  return (
    <main className="mx-auto max-w-3xl p-4 sm:p-8">
      <h1 className="mb-4 text-2xl font-semibold">Exercises</h1>
      <div className="mb-6 flex flex-col gap-4">
        <ExerciseSearchForm
          key={search.search ?? ''}
          initialText={search.search ?? ''}
          onSearch={(text) => apply({ ...search, search: text, page: undefined })}
        />
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
          {FILTERS.map(({ key, label, options }) => (
            <ExerciseFilterSelect
              key={key}
              label={label}
              options={options}
              value={search[key] ?? ''}
              onChange={(value) => apply({ ...search, [key]: value, page: undefined })}
            />
          ))}
        </div>
      </div>
      {isPending ? (
        <p role="status">Loading exercises...</p>
      ) : isError ? (
        <p role="alert" className="text-red-700">
          Could not load exercises. Try again later.
        </p>
      ) : (
        <div className="flex flex-col gap-4">
          <p role="status" className="font-medium">
            {totalLabel(data.totalCount)}
          </p>
          {data.totalCount === 0 ? (
            <p>No exercises match your search and filters.</p>
          ) : (
            <>
              <ExerciseList exercises={data.items} />
              <ExercisePager page={page} pageCount={pageCount} onPageChange={(next) => apply({ ...search, page: next })} />
            </>
          )}
        </div>
      )}
    </main>
  )
}
