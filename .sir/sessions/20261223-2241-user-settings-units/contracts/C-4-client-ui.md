<!-- frozen: 20261223-2241-user-settings-units, Gate 2 -->

# C-4 Account page: Weight unit section

Producer: T5 (`src/DMFitness.Client/src/pages/AccountPage.tsx`, `src/DMFitness.Client/src/components/WeightUnit*.tsx`,
`src/DMFitness.Client/src/api/settings*.ts`, `src/DMFitness.Client/src/components/AppHeader.tsx`).
Consumers: T6 (Playwright), T7 (the README's manual check).

Quoted text is exact: an accessible name, a visible label or a message, matched case-sensitively.
"Role" is the ARIA role a Testing Library or Playwright `getByRole` query finds. The page stays at
`/account`, behind `RequireAuth`; its level-1 heading "Account" and its name and email list are
unchanged.

## Data

- The page reads the settings through TanStack Query under the key `['settings']`, whose query
  function calls `GET /api/settings` (C-1).
- A save sends `PUT /api/settings` with the body exactly `{"weightUnit":"<value>"}` and, through
  `apiClient`, `X-Requested-With: XMLHttpRequest`.
- On a 200, the response body becomes the data of the `['settings']` query, so the page shows the
  saved unit without waiting for a refetch.

## States

| State | What the page shows below the name and email list |
|---|---|
| GET pending | Role `status`, text "Loading settings...". No radio. |
| GET failed (any non-2xx, or no response) | Role `alert`, text "Could not load your settings. Try again later.". No radio. |
| GET succeeded | The Weight unit group below. |

## The Weight unit group

- A `fieldset` whose `legend` reads "Weight unit": role `group`, accessible name "Weight unit".
- Inside it, two native `<input type="radio">` sharing one `name`, in this order, each named by
  its visible label:

  | Accessible name | Value |
  |---|---|
  | "Kilograms (kg)" | `kg` |
  | "Pounds (lb)" | `lb` |

- Exactly one radio is checked: the unit of the settings query's data (so `kg` for a user who
  never saved, because the API answers `kg`).
- Choosing the unchecked radio, by pointer or with the arrow keys, sends one save with its value.
  - **While the save is in flight**, the chosen radio is shown checked, both radios stay enabled
    and focusable, and choosing again sends no request.
  - **On success**, the saved unit is checked and role `status` reads "Weight unit saved.".
  - **On failure** (any non-2xx, or no response), role `alert` reads "Could not save your weight
    unit. Try again later.", and the unit saved before the attempt is checked again.
  - Each message is removed when the next save starts.
- Each radio input is at least 24 by 24 CSS pixels (WCAG 2.2 success criterion 2.5.8, AA).
- At a 360-pixel-wide viewport the Account page has no horizontal scrolling.

## Header link

Added at Gate 2 (D3), because nothing linked to `/account`.

- Signed in, the banner's navigation named "Main" holds exactly two links, in this order:
  "Exercises" to `/exercises` (unchanged) and "Account" to `/account`.
- Signed out, there is no "Account" link, as there is no "Exercises" link.
