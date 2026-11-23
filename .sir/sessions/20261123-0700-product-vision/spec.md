# Product vision

Record what DM Fitness is for, its short- and long-term goals, and a session-sized backlog for the
next milestones, so later sessions build from an agreed product.

## Context

At `97f54a4` (`main`, after PR #3) the repository holds the foundation from session
`20261120-0335-foundation`: a .NET 10 API in clean-architecture layers, a React 19 + Vite client,
one health path end to end, tests, and local SQL Server, Key Vault and Application Insights wiring.
There are no domain features, no auth, and no CI or deployment. `README.md` calls it a skeleton, and
no document states what the product is. The discuss phase settled the product (E1-E8 in
`discussion.md`). This session writes those decisions down. It changes documents only.

## Definition of done

1. `docs/vision.md` states the purpose: a phone-first app to log workouts and plan programs.
2. The vision states the audience as decided in E1.
3. The vision states usability and accessibility as principles, with the bar WCAG 2.2 AA.
4. The vision states phone first, an installable PWA, and desktop later.
5. The vision states the MVP: log and plan, the three training types, online first, SSO first.
6. The vision states the long-term goals: progress analytics and social/sharing.
7. The vision lists what is not planned and what is not in the MVP.
8. Every vision statement traces to a Decision, and the vision states no date, metric or technology
   outside them.
9. `docs/roadmap.md` has milestones 1-6, each with an outcome and its features.
10. Milestone 1 is marked done with the foundation session id.
11. The three foundation backlog rows sit in the identity milestone, each summarised by its session
    id and key words, without the file paths or line citations the rows carry (Gate 2 D2).
12. The catalog research (candidates, licences, URLs, recommendation) sits under the MVP catalog
    feature.
13. The roadmap has a "Not planned" list of exactly the three items.
14. CI is the first identity feature and Azure deployment the last MVP feature.
15. The units decision is recorded.
16. WCAG 2.2 AA is a standing principle of the roadmap, not a feature row.
17. `.sir/backlog.md` gains exactly 11 rows for milestones 2 and 3, in the existing format, in
    roadmap order.
18. The three foundation rows are byte-identical (CR stripped), appear once each, and nothing else in
    the file changed.
19. Later milestones get no backlog rows.
20. `README.md` points to both documents and says what DM Fitness will be.
21. The rest of `README.md` is unchanged.
22. No deliverable cites `.sir/sessions/`, a contract path or a file:line location.
23. No line in the new docs is longer than 100 characters.
24. Human check at Gate 3 (Gate 2 D3): the user reads `docs/vision.md` and `docs/roadmap.md` on the
    branch and confirms they say what was agreed.

## Scope

`docs/vision.md` (new), `docs/roadmap.md` (new), an append to `.sir/backlog.md` (11 rows), and a
short pointer in `README.md`.

### Not in scope

- Any code, package, project, CI or infrastructure change. The CI and Azure rows are backlog items
  for later sessions.
- Backlog rows for milestones 4-6, which stay in the roadmap at feature level.
- Rewording or removing the three existing foundation backlog rows.
- Importing any exercise data or images.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Units | kg/lb is a per-user preference. Values are stored in kg and converted for display. | 4 | `discussion.md` "Open for the spec phase": kg/lb preference "is the expected default" |
| Where CI and deployment sit | CI on pull requests (GitHub Actions) is the first identity feature, because it is cheap and protects every later session. Azure deployment is the last MVP feature, before the first real use. Gate 2 D1 confirmed it. | 4 | `discussion.md` roadmap item 3: "live" belongs at or before the end of the MVP |
| Exercise catalog source (E6) | Seed from free-exercise-db's data fields (Unlicense), without its images, whose provenance neither README states. Add user-defined custom exercises. wger (data CC BY-SA 3.0, code AGPL 3+) is share-alike and not a default. ExerciseDB is a commercial API with no dataset licence found, so it is excluded. | 3 | https://github.com/yuhonas/free-exercise-db ; https://github.com/wrkout/exercises.json ; https://wger.readthedocs.io/en/latest/ |
| Does the PWA row need a service worker? | Only as far as installability needs one. There is no offline caching, because offline is milestone 5. Chrome dropped the service-worker requirement for installing from the menu (108 mobile, 112 desktop), but its install-prompt check still passes with a fetch-handling service worker. | 3 | https://developer.chrome.com/blog/update-install-criteria |
| Session-sized cut | 11 new rows: CI (milestone 2), then catalog seed, custom exercises, settings with units, strength and bodyweight logging, cardio logging, history, programs/routines, start workout from a program, PWA shell, and Azure deployment (milestone 3). The three foundation rows complete milestone 2. | 4 | architect decomposition. Seed and custom exercises are split because each is one session. |
| Which agent writes prose | `sir-architect`, `architecture` domain, for all three tasks. There is no docs agent. | 1 | the foundation session's T6 used the same agent for README.md and CLAUDE.md |
| Build concurrency, injected defects | No task runs a build or injects a defect. T1 and T2 run in parallel. T3 follows both only so its links resolve. | 1 | every criterion is a grep, awk, sed or sha256sum over Markdown (`manifest.json`) |
| Line endings | There is no `.gitattributes`. `core.autocrlf=true` comes from the system git config, and README.md and backlog.md are CRLF in the working tree. Every hash or byte criterion reads the working-tree file with CR stripped. | 1 | `find` found no `.gitattributes`. `grep -c $'\r$'` gives 87 of 87 and 8 of 8. |
| Line width | At most 100 characters, except table rows | 1 | README.md longest line is 98 (awk `length`) |
| Grep flags | No criterion combines `grep -i` with `-F`, because Git Bash's GNU grep 3.0 aborts on it (exit 134) | 1 | the architect reproduced it with `grep -i -F -q abc <<< xABCx` |
| Backlog row date | The date of the session id, `2026-11-23`. The criterion checks it against the id, not against a literal date. | 1 | `.sir/backlog.md` header: "the date, the session id, and the action" |

## Contracts

- [`contracts/product-docs.md`](contracts/product-docs.md): document paths and links, milestone
  numbers and titles, the not-planned and not-in-the-MVP items, the accessibility bar, the units
  decision, and both documents' outlines.

## Open questions

None. Gate 2 settled D1 (CI first in Identity, Azure deployment last in the MVP), D2 (the roadmap
summarises the foundation rows without their citations) and D3 (item 24 is a Gate 3 human check).
