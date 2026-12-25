<!-- frozen: 20261223-2241-user-settings-units, Gate 2 -->

# C-1 Settings HTTP API

Producer: T1 (`src/DMFitness.Web/Features/Settings/**`, `src/DMFitness.Application/Features/Settings/**`).
Consumers: T3 (integration tests), T5 (`settingsApi` in the client), T6 (the Playwright stub).

Declarations only. Both operations act on the signed-in caller's own settings, identified by the
DM Auth `sub` the session carries (`ICurrentUser.Subject`). No request or response carries a
subject, an id or a timestamp.

## Operations

| Operation id | Method and path | Tag | Success | Errors | OpenAPI response codes |
|---|---|---|---|---|---|
| `getSettings` | `GET /api/settings` | `Settings` | 200 `UserSettings` | 401 | exactly `200`, `401` |
| `updateSettings` | `PUT /api/settings` | `Settings` | 200 `UserSettings` | 400, 401 | exactly `200`, `400`, `401` |

Each operation has a non-empty OpenAPI `summary`. In the OpenAPI document, the request body schema
of `updateSettings` and the 200 response schema of both operations each declare a property named
`weightUnit`.

## Bodies (JSON, camelCase)

```
UserSettings        = { weightUnit: "kg" | "lb" }            // response of both operations; exactly this one member
UserSettingsRequest = { weightUnit?: string | null }          // request body of updateSettings
```

- The response member set is exact: no other member is serialised. `weightUnit` is lowercase
  `kg` or `lb`, because it is the stored string itself. No enum crosses the wire, so the
  `JsonStringEnumConverter` the API registers (`Program.cs:63-64`), which writes PascalCase names,
  never applies to it.
- The request value is compared ordinally: only the exact strings `kg` and `lb` are accepted.
  The member name is bound as ASP.NET Core's web JSON defaults bind it (case-insensitively).
- A request member not declared above, `ownerSubject` and `id` among them, is ignored, never 400.

## Behaviour

- `getSettings` answers the caller's saved unit, or `kg` when the caller has no settings record.
  It never writes: not on a first visit, not ever.
- `updateSettings` creates the caller's record on the caller's first save and updates that same
  record on every later save; it answers the unit now saved. It is idempotent: saving the unit
  already saved answers 200 and changes nothing stored (the record's last-modified time included).
- A request that answers anything but 200 writes nothing.

## Order of checks

```
GET:  session (401) -> 200
PUT:  X-Requested-With (400, CsrfHeaderMiddleware) -> session (401) -> body binding (framework 4xx)
      -> validation (400 ValidationProblem) -> 200
```

## Error cases

- **401**: no signed-in session, for both operations (the fallback authorization policy). Body
  shape not promised by this contract.
- **400, anti-forgery**: a PUT without `X-Requested-With: XMLHttpRequest`, signed in or not:
  ProblemDetails whose `title` is `The X-Requested-With header is missing or invalid.`
  (`CsrfHeaderMiddleware`), unchanged.
- **400, validation**: `weightUnit` absent, `null`, or a string other than exactly `kg` or `lb`
  (`""`, `KG`, `Kg`, `LB`, `pounds`, `kg ` and ` lb` among them): ValidationProblem
  (`application/problem+json`) whose `errors` keys are exactly `["weightUnit"]`, holding the
  one message `weightUnit must be kg or lb.` A subject longer than 255 characters would be
  reported under `ownerSubject`; DM Auth issues none.
- **Framework 4xx, not measured at spec**: a body that is not a JSON object, a `weightUnit` that
  is a JSON number, array, object or boolean, or a missing body, fails ASP.NET Core's body binding
  before validation. This contract promises only that the status is not 2xx and nothing is
  written; T3 is not required to test these inputs.
- **500, the first-save race**: two concurrent first saves by the same caller both find no record;
  the second insert fails on the unique index `IX_UserSettings_OwnerSubject` (SQL Server error
  2601), which propagates as an unhandled exception and answers 500 ProblemDetails from
  `GlobalExceptionHandler`. The first save's record stands; the failed request writes nothing; a
  retry updates the existing record. No 409 is answered and nothing catches the exception. Only
  one user can race on a record (its key is that user's own subject), and the client never sends
  a second save while one is in flight (C-4).
