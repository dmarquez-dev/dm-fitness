<!-- frozen: 20261222-2319-custom-exercises, Gate 2 -->

# Client UI contract: routes, accessible names, messages

Implemented by T6; consumed by T7 (Playwright) and T8 (the README's manual check). Quoted text is
exact: an accessible name, a visible label or a message, matched case-sensitively. "Role" is the
ARIA role a Testing Library or Playwright `getByRole` query finds. Every route below except the
health page is guarded by `RequireAuth`, as the existing exercise routes are.

## Routes

| Path | Page |
|---|---|
| `/exercises` | The list. URL search params `search`, `muscle`, `equipment`, `level`, `category`, `source`, `page`. `source` is kept only when it is `catalog` or `mine`; anything else is dropped, which reads as All. |
| `/exercises/new` | The create form. |
| `/exercises/$exerciseId` | The detail. |
| `/exercises/$exerciseId/edit` | The edit form, filled with the exercise's current values. For a catalog exercise or an id the API answers 404 for, it shows the level-1 heading "Exercise not found" and no form. |

## List (`/exercises`)

- A combobox named "Source" with three options, in order: "All" (value `''`), "Catalog"
  (`catalog`), "Mine" (`mine`). Choosing one sets `source` in the URL (removing it for All),
  drops `page`, and requests the list with that `source`.
- A link named "New exercise" that opens `/exercises/new`.
- Every list item of a custom exercise (`isCustom` true) shows the visible text "Custom" inside
  that list item; a catalog item shows no such text. The marker is text, never color alone.

## Detail (`/exercises/$exerciseId`)

- A custom exercise shows the visible text "Custom" outside the level-1 heading (the heading's
  name stays the exercise name), a link named "Edit" to `/exercises/$exerciseId/edit`, and a
  button named "Delete".
- A catalog exercise shows no "Custom" text, no "Edit" link and no "Delete" button.
- "Delete" opens a confirmation with role `alertdialog`, accessible name "Delete exercise", whose
  content includes the exercise's name and two buttons, "Delete" and "Cancel". Focus moves into
  the dialog when it opens, onto "Cancel".
  - "Cancel" or Escape closes it, deletes nothing, and returns focus to the page's "Delete"
    button.
  - Its "Delete" sends the DELETE; on success the app navigates to `/exercises`. On failure the
    dialog stays open and shows, with role `alert`, "Could not delete this exercise. Try again
    later."

## Form (`/exercises/new` and `/exercises/$exerciseId/edit`)

Level-1 heading "New exercise" or "Edit exercise". Controls, in this order, each with a visible
label that is also its accessible name:

| Accessible name | Role | Empty choice | Notes |
|---|---|---|---|
| "Name" | `textbox` | | |
| "Level" | `combobox` | "Choose a level" (`''`) | options: EXERCISE_LEVELS |
| "Category" | `combobox` | "Choose a category" (`''`) | options: EXERCISE_CATEGORIES |
| "Force" | `combobox` | "None" (`''`, sent as null) | options: EXERCISE_FORCES |
| "Mechanic" | `combobox` | "None" (`''`, sent as null) | options: EXERCISE_MECHANICS |
| "Equipment" | `combobox` | "None" (`''`, sent as null) | options: EXERCISE_EQUIPMENT |
| "Primary muscles" | `group` | | one `checkbox` per EXERCISE_MUSCLES value, named by the value |
| "Secondary muscles" | `group` | | the same 17 checkboxes |
| "Instructions" | `textbox` (multi-line) | | its accessible description includes "One step per line."; each line that is not blank after trimming becomes one step, trimmed, in order |

Option text is the vocabulary value itself. The submit button is "Create exercise" (create) or
"Save changes" (edit); a link "Cancel" returns to `/exercises` (create) or to the detail (edit).
On success the app navigates to the saved exercise's detail page.

### Errors

A field error is shown next to its field, is the field's accessible description
(`aria-describedby`), and marks the field `aria-invalid="true"`; a group's error describes the
group. On a failed submit (client-side or from the API) focus moves to the first field in form
order that has an error. What the user typed is kept in every case.

Client-side messages, checked before any request is sent:

| Field | Rule | Message |
|---|---|---|
| Name | blank after trimming | "Enter a name." |
| Name | over 100 characters after trimming | "Name must be at most 100 characters." |
| Level | none chosen | "Choose a level." |
| Category | none chosen | "Choose a category." |
| Instructions | more than 30 steps | "Use at most 30 steps." |
| Instructions | a step over 1000 characters | "Each step must be at most 1000 characters." |

From the API:

- 400 with `errors`: each of the keys `name`, `level`, `category`, `force`, `mechanic`,
  `equipment`, `primaryMuscles`, `secondaryMuscles` and `instructions` shows its messages, as
  sent, on the control of the same name in the controls table ("Primary muscles" for
  `primaryMuscles`, and so on). A key outside that list is shown in the form-level alert below.
- 409: "You already have a custom exercise with this name." on Name.
- 404 on save (edit): the form-level alert reads "This exercise no longer exists."
- Anything else (another status, or no response): the form-level alert, role `alert`, above the
  submit button, reads "Could not save the exercise. Try again later."

## Size and layout

- Every control named on this page (the Source combobox, "New exercise", "Edit", both "Delete"
  buttons, "Cancel" buttons and links, every form control, every checkbox and the submit button)
  has a target of at least 24 by 24 CSS pixels (WCAG 2.2 success criterion 2.5.8, AA).
- At a 360-pixel-wide viewport the list, both forms and the detail page have no horizontal
  scrolling.
