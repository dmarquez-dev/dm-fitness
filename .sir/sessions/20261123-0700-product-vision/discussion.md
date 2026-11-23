# Product vision

Agree what DM Fitness is for, its short- and long-term goals, and a backlog of session-sized steps
to get there, and record it in the repository (`docs/vision.md`, `docs/roadmap.md`, rows appended
to `.sir/backlog.md`, a pointer in `README.md`) so later sessions build from it.

## Context

At `97f54a4` (`main`, after PR #3) the repository holds the foundation from session
`20261120-0335-foundation`: a .NET 10 API in clean-architecture layers with CQRS plumbing, a React
19 + Vite + TanStack client, one health path end to end, unit/integration/Vitest/Playwright tests,
local SQL Server at `localhost\Dev`, Key Vault and Application Insights wiring. No domain features,
no auth, no CI or deployment. `README.md` describes it as a skeleton. No document yet states what
the product is.

`.sir/backlog.md` holds three rows, all from the foundation session (lines 6-8):

- line 6: add sign-in through DM Auth SSO to the API and client, and settle `credentials: 'include'`
  and `AllowCredentials` at the same time;
- line 7: reconcile the health contract's "any unhandled exception: 500" with
  `GlobalExceptionHandler` mapping `DomainException` to 400, in the first session that adds an
  endpoint raising one, with an integration test;
- line 8: align the client's no-credentials fetch with frontend-conventions §3 / react-format §7,
  decided in the DM Auth SSO session.

## Decisions

Track and process:

- Track: **Standard** (Gate 1, approved by the user).
- Branch `docs/product-vision`, `branchType` `docs`, per `CLAUDE.md` *Branching and pull requests*:
  records committed on the feature branch, the branch pushed, the user opens and merges the PR.
- Documents only: no code, package or project changes.
- The vision and roadmap live in `docs/vision.md` and `docs/roadmap.md`. `.sir/backlog.md` keeps
  its one-line-per-item format (date, session id, action in a sentence) and receives only the
  session-sized items of the **next** milestones, so `/sir:sir-up` can pick them up. Later
  milestones stay in the roadmap at feature level until they come close.
- The three existing backlog rows (lines 6-8) are placed into the roadmap's identity milestone and
  left as written.
- `README.md` gains a short pointer to the two documents and stops calling the product only a
  skeleton without saying what it will be.

Product (user answers, this phase):

- **E1 Audience:** mostly the user's personal tool, but intuitive and accessible enough for anyone
  to use. So: single primary user, no invite or admin features, but nothing assumes the user is the
  only account, and usability and accessibility are product principles (the spec states the bar,
  e.g. WCAG 2.2 AA).
- **E2 MVP scope:** **log workouts** and **plan programs**. Body/health tracking and coaching
  others are not in the MVP; coaching is out of scope for the product as stated today.
- **E3 Platform:** **phone first** (mobile-first responsive web app, installable PWA), with
  desktop/laptop layouts later.
- **E4 Long term:** **progress analytics** and **social / sharing**. AI coaching and third-party
  integrations were not chosen; the roadmap lists them as not planned rather than dropping them
  silently.
- **E5 Training types in the MVP:** strength / weights, bodyweight, and cardio / conditioning.
  Mobility/other is not in the MVP.
- **E6 Exercise catalog:** the user wants a **research round first**: if an exercise dataset has a
  permissive licence that works for this project, use it, or use it as a reference to build the
  initial catalog, plus user-defined custom exercises. The spec phase runs that bounded research
  round (per `sir-inference`), checks each candidate's licence terms and data shape, and records
  the finding and a recommended option in the roadmap, so the catalog session starts from a
  decision rather than a question. Licence risk is a hard filter (user memory: avoid licence-risk
  packages); a copyleft or share-alike dataset is flagged as such, not recommended as a default.
- **E7 Auth order:** **DM Auth SSO first**, before MVP features, so every workout and program has
  an owner from its first row and no stub identity or data migration is needed.
- **E8 Offline:** **online MVP, offline later**. Offline logging with sync is a later milestone.

Roadmap shape the spec turns into milestones (each with an outcome and its features):

1. Foundation, done (`20261120-0335-foundation`).
2. Identity: DM Auth SSO in API and client, plus backlog lines 6-8.
3. MVP, log and plan, phone first: exercise catalog (seed per E6, plus custom), workout logging for
   the three training types with history, programs/routines that a workout can be started from, a
   mobile-first installable PWA shell. Getting it live (CI and Azure deployment, out of scope in
   the foundation) belongs at or before the end of this milestone, since "live" is what SSO and a
   real first user need; the spec places it.
4. Progress analytics: PRs, trends, charts.
5. Offline logging with sync, and desktop layouts.
6. Social / sharing.

Open for the spec phase to settle from evidence or to state as Gate 2 decisions: units (kg/lb as a
user preference is the expected default), the exact session-sized cut of milestones 2-3 into
backlog rows, and where CI/deployment sits.

- Human check: the user reads `docs/vision.md` and `docs/roadmap.md` and confirms they say what was
  agreed here.
- Dispatch models: sir-sdlc defaults (architect, implementer and reviewer on `opus`, `sir-git` on
  `haiku`); `.sir/config.json` overrides only `disciplines`.
