# User settings: weight unit

Add per-user settings whose first setting is the weight unit, kg or lb, so that the workout
logging that follows (roadmap milestone 3 feature 4) can store every load in kg and show it in
the user's chosen unit. This is roadmap milestone 3 feature 3 (`docs/roadmap.md:61`) and the
backlog row `.sir/backlog.md:7`, picked as the next unit of work toward v1/MVP.

## Context

- Base: `main` at `b64afc0` (preflight fast-forwarded and printed this head).
- Closeout: PR mode, `gh` ready; preflight found no `CLAUDE.md` or auto-memory line overriding
  the PR closeout.
- The roadmap builds milestone 3 in order (`docs/roadmap.md:4-5`); features 1, 2 and 10 are done
  (`docs/roadmap.md:52`). Its units rule (`docs/roadmap.md:74-75`): kg/lb is a per-user
  preference, every load is stored in kg and converted for display in the user's unit.
- No load exists anywhere yet: workouts arrive in feature 4 (`.sir/backlog.md:8`).
- The signed-in user is read through `ICurrentUser` (`src/DMFitness.Application/Common/Interfaces/ICurrentUser.cs`),
  whose `Subject` is DM Auth's `sub` claim. Custom exercises are keyed by that subject in
  `Exercise.OwnerSubject` (`src/DMFitness.Domain/Entities/Exercise/Exercise.cs:118`).
- Endpoints are grouped per feature with `MapGroup` and `WithTags`, as
  `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs:54-55` does for `/api/exercises`.
- Migrations today (`git ls-files src/DMFitness.Infrastructure/Persistence/Migrations`):
  `20261203003725_AddExerciseCatalog`, `20261218233429_AddDataProtectionKeys`,
  `20261223002728_AddCustomExercises`, `20261223212416_RemoveExerciseAttributes`, each with its
  designer file, and `FitnessDbContextModelSnapshot.cs`. Existing migrations are history and are
  not edited.
- Client: the Account page is `src/DMFitness.Client/src/pages/AccountPage.tsx`, routed at
  `/account` in `src/DMFitness.Client/src/router.tsx:78-80` and shown only behind `RequireAuth`;
  today it lists the user's name and email.
- Lessons that bind this session's checks: `.sir/lessons.md:19`, `:20`, `:23` and `:29` (running
  the local DM Auth stack for a sign-in human check), `:30` (port 5173 free before an e2e run).

## Decisions

- Track: Standard (Gate 1). Branch `feat/user-settings-units`.
- A per-user settings record, keyed by the DM Auth subject, holding a weight unit of `kg` or
  `lb`; a new migration adds its table.
- A user with no settings record reads as `kg`; the record is created on first save, not at
  sign-in.
- `GET /api/settings` and `PUT /api/settings`, both requiring sign-in; the PUT answers 400
  ProblemDetails for a unit other than `kg` or `lb`. Both act only on the caller's own record.
- The unit control is a section of the existing Account page (`/account`), not a new route.
- The client gains one tested kg/lb conversion and display helper (1 lb = 0.45359237 kg exactly),
  ready for workout logging. No screen shows a load in this session, because none exists yet.
- Tests: unit and integration tests for the record and the endpoints, Vitest for the helper and
  the Account page section, a Playwright spec for changing the unit.
- One predicted human check: signed in against a local DM Auth, change the unit to lb, reload,
  see lb still selected, then set it back to kg.
- Dispatch models: implementers and reviews on opus, `sir-git` on haiku.
- Backlog row `.sir/backlog.md:7` is deleted at Gate 3 once its checks pass, and the roadmap's
  milestone 3 status line (`docs/roadmap.md:52`) records feature 3 as done.
