import { Link } from '@tanstack/react-router'
import { useRef, useState } from 'react'

import { ExerciseDeleteDialog } from './ExerciseDeleteDialog'

const actionClassName =
  'inline-flex min-h-6 min-w-6 items-center rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-900 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

interface ExerciseOwnerActionsProps {
  exerciseId: string
  exerciseName: string
  isDeleting: boolean
  deleteFailed: boolean
  // Sends the delete; called only from the confirmation.
  onDelete: () => void
  // The confirmation closed without deleting.
  onDeleteDismissed: () => void
}

// Edit and Delete for the owner of a custom exercise. Delete asks first.
export function ExerciseOwnerActions({
  exerciseId,
  exerciseName,
  isDeleting,
  deleteFailed,
  onDelete,
  onDeleteDismissed,
}: ExerciseOwnerActionsProps) {
  const [confirming, setConfirming] = useState(false)
  const deleteButtonRef = useRef<HTMLButtonElement>(null)

  function closeConfirmation() {
    setConfirming(false)
    deleteButtonRef.current?.focus()
    onDeleteDismissed()
  }

  return (
    <div className="mb-4 flex flex-wrap gap-3">
      <Link to="/exercises/$exerciseId/edit" params={{ exerciseId }} className={actionClassName}>
        Edit
      </Link>
      <button ref={deleteButtonRef} type="button" className={actionClassName} onClick={() => setConfirming(true)}>
        Delete
      </button>
      {confirming ? (
        <ExerciseDeleteDialog
          exerciseName={exerciseName}
          isDeleting={isDeleting}
          failed={deleteFailed}
          onConfirm={onDelete}
          onCancel={closeConfirmation}
        />
      ) : null}
    </div>
  )
}
