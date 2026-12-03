import { type FormEvent, useId } from 'react'

const focusRingClassName = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700'

interface ExerciseSearchFormProps {
  initialText: string
  onSearch: (text: string) => void
}

// Uncontrolled: typing sends nothing; the text is read once, on submit. The parent remounts this form
// (with a key) when the URL's search changes, so the box always starts from the applied value.
export function ExerciseSearchForm({ initialText, onSearch }: ExerciseSearchFormProps) {
  const inputId = useId()

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const text = new FormData(event.currentTarget).get('search')
    onSearch(typeof text === 'string' ? text.trim() : '')
  }

  return (
    <form role="search" className="flex flex-col gap-1" onSubmit={handleSubmit}>
      <label htmlFor={inputId} className="text-sm font-medium text-slate-700">
        Search exercises
      </label>
      <div className="flex min-w-0 gap-2">
        <input
          id={inputId}
          name="search"
          type="search"
          defaultValue={initialText}
          className={`min-w-0 flex-1 rounded-md border border-slate-300 bg-white px-3 py-1.5 ${focusRingClassName}`}
        />
        <button
          type="submit"
          className={`shrink-0 rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium hover:bg-slate-100 ${focusRingClassName}`}
        >
          Search
        </button>
      </div>
    </form>
  )
}
