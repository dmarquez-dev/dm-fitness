# DM Fitness roadmap

The milestones that take DM Fitness from its foundation to the product described in the
[vision](vision.md). Milestones are delivered in order, and each lists its features in the order
they are built, unless its status says otherwise.

## How to read this roadmap

- Every milestone states its outcome and its status, then its features in delivery order.
- The session-sized items of the next milestones are rows in `.sir/backlog.md`, where a new
  session picks them up. Later milestones stay here at feature level until they come close, and
  are cut into backlog rows then.
- Accessibility is a standing principle, not a feature of its own: every UI feature meets
  WCAG 2.2 AA and is designed mobile-first, phone layout before any larger one.

## Milestone 1: Foundation

**Outcome:** a working skeleton every later feature builds on, with one path running end to end.

**Status:** Done, in session `20261120-0335-foundation`.

1. A .NET 10 API in clean-architecture layers, with CQRS plumbing and global error handling.
2. A React 19, Vite and TanStack client calling the API's health path.
3. Unit, integration, Vitest and Playwright tests, local SQL Server, and Key Vault and
   Application Insights wiring.

## Milestone 2: Identity

**Outcome:** every request has a signed-in owner, so every workout and program belongs to a user
from its first row, and every pull request is checked before it merges.

**Status:** Done, in sessions `20261124-0131-ci-pull-requests` and `20261202-0008-dm-auth-sso`. Its feature 3 stays open in `.sir/backlog.md`, as the row that begins "In the first session that adds an endpoint raising a `DomainException`, add an integration test".

1. CI on pull requests through GitHub Actions: build and test the API and lint, build and test the
   client on every pull request, so every later session is protected. It comes first because it
   is cheap.
2. Sign-in through DM Auth SSO in the API and the client, settling at the same time whether the
   client sends `credentials: 'include'` and the CORS policy calls `AllowCredentials`
   (backlog row from `20261120-0335-foundation`).
3. Reconcile the health contract's "any unhandled exception: 500" with `GlobalExceptionHandler`,
   which maps `DomainException` to 400, in the first session that adds an endpoint raising one,
   checked by an integration test (backlog row from `20261120-0335-foundation`).
4. Align the client's no-credentials fetch with frontend-conventions §3 and react-format §7,
   decided in the DM Auth SSO session, changing whichever side loses (backlog row from
   `20261120-0335-foundation`).

## Milestone 3: MVP: log and plan

**Outcome:** on a phone, a signed-in user logs strength, bodyweight and cardio workouts, sees their
history, and plans programs that a workout starts from, in a live deployment.

**Status:** In progress. Features 1 and 10 are done.

Deployment, feature 10, was moved ahead of the remaining MVP features, so that each of them reaches
production as it merges. It keeps its number in the list. DM Fitness has been live since 2026-12-21,
and every merge to `main` deploys through the CI/CD workflow. The [runbook](deployment.md) covers
operation. v1 is still all of this milestone: deploying early does not make v1 smaller.

1. Exercise catalog, seeded from free-exercise-db's data fields as recommended below.
2. User-defined custom exercises, alongside the seeded catalog.
3. User settings, starting with the kg/lb units preference.
4. Workout logging for strength/weights and bodyweight exercises: sets, reps and load.
5. Cardio and conditioning logging: duration and distance.
6. Workout history.
7. Programs and routines.
8. Starting a workout from a program.
9. A mobile-first installable PWA shell: a web app manifest and installability only, no offline.
10. Azure deployment, live before the first real use. The client, at `dmfitness.dev`, and the API,
    at `api.dmfitness.dev`, run in IIS on `vm-shared`, the Windows VM they share with DM Auth. The
    database is on that VM's SQL Server Express. The two addresses are on the same site, which the
    session cookie needs: it is `SameSite=Lax`, so the browser would not send it with the client's
    requests to an API on another site.

Units: kg/lb is a per-user preference. Every load is stored in kg and converted for display in
the user's chosen unit.

Body/health tracking and mobility are not in the MVP. They are not declared never planned.

### Exercise catalog research

The candidates checked for the seed catalog, with licence risk as a hard filter:

- **free-exercise-db** (https://github.com/yuhonas/free-exercise-db): Unlicense, public domain.
  800+ exercises as JSON, with fields including `name`, `force`, `level`, `mechanic`,
  `equipment`, `primaryMuscles`, `secondaryMuscles`, `instructions` and `category`, plus image
  paths.
- **exercises.json** (https://github.com/wrkout/exercises.json): also Unlicense. free-exercise-db
  is restructured from it.
- **wger** (https://wger.readthedocs.io/en/latest/): code under AGPL 3+, exercise data under
  CC BY-SA 3.0. The data is share-alike, so it is not recommended as the default.
- **ExerciseDB**: a commercial API, and no dataset licence was found, so it is excluded.

Recommendation: seed the catalog from free-exercise-db's data fields. Do not import its images in
the first catalog session, because neither README states where the images came from; revisit
them once their provenance is known. Add user-defined custom exercises next to the seed. A
copyleft or share-alike dataset is not a default.

## Milestone 4: Progress analytics

**Outcome:** a user sees how their training is going, from the workouts they have logged.

**Status:** Not started.

1. Personal records per exercise.
2. Trends in volume, load and frequency over time.
3. Charts of those trends and records.

## Milestone 5: Offline and desktop

**Outcome:** logging works without a connection, and the app is comfortable on a larger screen.

**Status:** Not started.

1. Offline logging with sync once the connection returns.
2. Desktop and laptop layouts.

## Milestone 6: Social and sharing

**Outcome:** a user shares their training with other people.

**Status:** Not started.

1. Social features between users.
2. Sharing workouts, programs and progress.

## Not planned

These were considered and not chosen. They are listed so that they are not dropped silently.

- AI coaching
- third-party integrations
- coaching others
