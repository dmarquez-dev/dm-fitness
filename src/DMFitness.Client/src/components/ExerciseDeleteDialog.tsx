import { type KeyboardEvent, type MouseEvent, useId, useRef } from 'react'

const buttonClassName =
  'min-h-6 min-w-6 rounded-md px-4 py-2 text-sm font-medium focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

interface ExerciseDeleteDialogProps {
  exerciseName: string
  isDeleting: boolean
  failed: boolean
  onConfirm: () => void
  onCancel: () => void
}

// A modal confirmation. Focus starts on Cancel, Tab wraps between its two buttons, and a pointer
// press anywhere in the overlay outside them leaves focus where it was. Escape cancels. The caller
// returns focus to whatever opened it.
export function ExerciseDeleteDialog({ exerciseName, isDeleting, failed, onConfirm, onCancel }: ExerciseDeleteDialogProps) {
  const titleId = useId()
  const descriptionId = useId()
  const confirmRef = useRef<HTMLButtonElement>(null)
  const cancelRef = useRef<HTMLButtonElement>(null)

  function handleKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key === 'Escape') {
      event.preventDefault()
      onCancel()
      return
    }
    if (event.key !== 'Tab') return
    const first = cancelRef.current
    const last = confirmRef.current
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault()
      last?.focus()
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault()
      first?.focus()
    }
  }

  // A press on the backdrop or the dialog's text would otherwise move focus to the page body,
  // where handleKeyDown no longer hears Escape or Tab.
  function handleMouseDown(event: MouseEvent<HTMLDivElement>) {
    if (event.target instanceof Element && event.target.closest('button')) return
    event.preventDefault()
  }

  return (
    <div
      onMouseDown={handleMouseDown}
      className="fixed inset-0 z-10 flex items-center justify-center bg-slate-900/50 p-4"
    >
      <div
        role="alertdialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={descriptionId}
        onKeyDown={handleKeyDown}
        className="flex w-full max-w-md min-w-0 flex-col gap-4 rounded-lg bg-white p-6 shadow-lg"
      >
        <h2 id={titleId} className="text-lg font-semibold">
          Delete exercise
        </h2>
        <p id={descriptionId} className="wrap-anywhere">
          Delete “{exerciseName}”? This cannot be undone.
        </p>
        {failed ? (
          <p role="alert" className="text-sm text-red-700">
            Could not delete this exercise. Try again later.
          </p>
        ) : null}
        <div className="flex flex-wrap justify-end gap-3">
          <button
            ref={cancelRef}
            type="button"
            autoFocus
            onClick={onCancel}
            className={`${buttonClassName} border border-slate-300 bg-white text-slate-900 hover:bg-slate-100`}
          >
            Cancel
          </button>
          <button
            ref={confirmRef}
            type="button"
            aria-disabled={isDeleting}
            onClick={() => {
              if (!isDeleting) onConfirm()
            }}
            className={`${buttonClassName} bg-red-700 text-white hover:bg-red-800 aria-disabled:cursor-not-allowed aria-disabled:opacity-60`}
          >
            Delete
          </button>
        </div>
      </div>
    </div>
  )
}
