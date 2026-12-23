interface ExerciseFieldErrorProps {
  id: string
  message: string | undefined
}

// A field's error, shown below it; the field names this element's id in aria-describedby.
export function ExerciseFieldError({ id, message }: ExerciseFieldErrorProps) {
  if (message === undefined) return null
  return (
    <p id={id} className="text-sm text-red-700">
      {message}
    </p>
  )
}
