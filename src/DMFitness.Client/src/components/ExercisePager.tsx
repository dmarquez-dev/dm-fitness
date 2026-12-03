interface ExercisePagerProps {
  page: number
  pageCount: number
  onPageChange: (page: number) => void
}

const buttonClassName =
  'rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

export function ExercisePager({ page, pageCount, onPageChange }: ExercisePagerProps) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-2">
      <button
        type="button"
        className={buttonClassName}
        disabled={page <= 1}
        onClick={() => onPageChange(page - 1)}
      >
        Previous page
      </button>
      <p className="text-sm text-slate-600">
        Page {page} of {pageCount}
      </p>
      <button
        type="button"
        className={buttonClassName}
        disabled={page >= pageCount}
        onClick={() => onPageChange(page + 1)}
      >
        Next page
      </button>
    </div>
  )
}
