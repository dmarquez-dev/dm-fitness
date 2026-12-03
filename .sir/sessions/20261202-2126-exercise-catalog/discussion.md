# Exercise catalog

A signed-in user can browse and search a seeded exercise catalog on a phone, served from SQL
Server through a new read API. This is roadmap milestone 3 feature 1, the backlog row at
`.sir/backlog.md:7`.

## Context

- Milestones 1 and 2 are delivered (sessions `20261120-0335-foundation`,
  `20261124-0131-ci-pull-requests`, `20261202-0008-dm-auth-sso`), but `docs/roadmap.md:32` still
  reads milestone 2 **Status: Not started**, and milestone 3 reads Not started too.
- `src/DMFitness.Infrastructure/Persistence/FitnessDbContext.cs` maps no entities; it serves only
  the database health check. `git ls-files "*Migrations*"` printed nothing at `bdb9f91`, so this
  session adds the repository's first EF Core migration.
- Infrastructure references `Microsoft.EntityFrameworkCore.SqlServer` 10.0.15.
- The catalog source was researched in `20261123-0700-product-vision` and recorded at
  `docs/roadmap.md` "Exercise catalog research": free-exercise-db
  (https://github.com/yuhonas/free-exercise-db), Unlicense, data fields only, no images.
- Every later MVP feature builds on the catalog: custom exercises (`.sir/backlog.md:8`), workout
  logging (`:10`), programs (`:13`) and starting a workout from a program (`:14`).
- Sign-in through DM Auth SSO exists; the client guards routes with `RequireAuth`
  (`src/DMFitness.Client/src/auth/RequireAuth.tsx`), and the API reads the user through
  `ICurrentUser`.
- Under PR mode, preflight reported `gh` ready and one auto-memory override line,
  `memory/conventions-must-match-best-practice.md:18`, which is about PRs in `../dm-conventions`;
  this session follows the plugin's PR closeout.

## Decisions

- Track: Standard (Gate 1). Branch `feat/exercise-catalog`.
- E1 (ambiguous: the request named the roadmap/backlog, not an item): the user chose the exercise
  catalog over the auth hardening rows (`.sir/backlog.md:18-20`) and the client cleanup rows
  (`:17`, `:23-25`).
- Domain: an `Exercise` entity in `DMFitness.Domain`, mapped in `FitnessDbContext`, with the
  first EF Core migration.
- Seed data: free-exercise-db's data fields only (name, force, level, mechanic, equipment,
  primaryMuscles, secondaryMuscles, instructions, category), no images, vendored as a JSON file in
  Infrastructure, with the source URL, the pinned commit and the Unlicense recorded next to it. The
  spec phase checks the licence and the field list against the repository itself before pinning
  the commit.
- Seeding runs through EF Core's `UseSeeding`/`UseAsyncSeeding`, idempotently, not through
  `HasData`, which would put 800+ rows into a migration.
- Seeded exercises are global rows with no owner. User-owned custom exercises are the next
  session (`.sir/backlog.md:8`); the schema leaves room for an owner column without adding one.
- Read API, authenticated, through the existing CQRS dispatcher: a paged list with server-side
  name search (contains) and optional muscle, equipment, level and category filters, and a get by
  id.
- Client: a mobile-first, WCAG 2.2 AA browse and search screen and an exercise detail view,
  behind `RequireAuth`, with Vitest and Playwright coverage.
- Docs: mark roadmap milestone 2 Done and milestone 3 In progress in `docs/roadmap.md`; add
  README notes on migrating and seeding the local database.
- `.sir/backlog.md:6` (the DomainException 400 integration test) stays open unless an endpoint
  added here raises a `DomainException`.
- One human check at Gate 3: on a phone-width viewport against local SQL Server, signed in, the
  catalog lists seeded exercises, search and filters narrow it, and an exercise opens to its
  detail.
