<!-- frozen: 20261123-0700-product-vision, Gate 2 -->

# Product documents: shared names

Declarations shared by T1 (`docs/vision.md`), T2 (`docs/roadmap.md`, `.sir/backlog.md`) and T3
(`README.md`), which run without seeing each other's files. Each task writes these names exactly
as declared here; none of them is defined anywhere else. This file declares names and outlines
only; it holds no document text to copy.

## Document paths

| Document | Owner | Linked from README.md as | Linked from the other document as |
|---|---|---|---|
| Vision | T1 | `docs/vision.md` | `vision.md` |
| Roadmap | T2 | `docs/roadmap.md` | `roadmap.md` |

A link is written as a Markdown inline link whose target is the path above, optionally followed
by a `#` fragment. Neither document links to any path under `.sir/sessions/`.

Failure: a link whose target is not one of these paths, or a path that does not exist when T3
runs (T3 depends on T1 and T2 for this reason).

## Milestones

Exact numbers and titles. The roadmap writes each as a level-2 heading
`## Milestone <n>: <title>`; any other document refers to a milestone as `Milestone <n>`,
optionally followed by its title.

| n | Title | Status when this session ends |
|---|---|---|
| 1 | Foundation | done (session `20261120-0335-foundation`) |
| 2 | Identity | not done |
| 3 | MVP: log and plan | not done |
| 4 | Progress analytics | not done |
| 5 | Offline and desktop | not done |
| 6 | Social and sharing | not done |

No other milestone exists. Backlog rows (T2) are appended for milestones 2 and 3 only.

## Not planned

Exactly these three items, by these words (case may vary at the start of a list item):

- AI coaching
- third-party integrations
- coaching others

## Not in the MVP

Not planned for the MVP, and not declared never planned:

- body/health tracking
- mobility

## Accessibility bar

`WCAG 2.2 AA`, written exactly so. It is a standing principle that every UI feature meets, not a
feature or milestone of its own.

## Units

kg/lb is a per-user preference; quantities are stored in kg and converted for display.

## Document outlines

`docs/vision.md`: a level-1 title, then exactly these level-2 headings, in this order:

1. `## What DM Fitness is for`
2. `## Who it is for`
3. `## Product principles`
4. `## Short-term goal: the MVP`
5. `## Long-term goals`
6. `## Not planned`

`docs/roadmap.md`: a level-1 title, the six milestone headings above in order, then
`## Not planned`. Other level-2 headings may precede milestone 1. Each milestone section holds
exactly one line beginning `**Outcome:** ` and exactly one beginning `**Status:** `, and lists its
features as its only column-0 numbered list (`1. `, `2. `, ...), in delivery order. Any other
material in a section (the catalog research, for example) uses prose, bullets or level-3
headings, never a column-0 numbered list.
