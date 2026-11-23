# DM Fitness vision

This document says what DM Fitness is for and where it is going. The
[roadmap](roadmap.md) turns these goals into milestones.

## What DM Fitness is for

DM Fitness is a phone-first app for logging workouts and planning training programs. You plan a
program, then log each workout as you train.

## Who it is for

DM Fitness is mostly its owner's personal tool. There is a single primary user, and the product
has no invite or admin features.

It must still be intuitive and accessible enough for anyone to use. Nothing in the product assumes
that its owner is the only account.

## Product principles

- **Usable by anyone.** Usability is a product principle, not a later polish step.
- **Accessible.** Accessibility is a product principle. Every UI feature meets WCAG 2.2 AA. This
  is a standing bar, not a feature of its own.
- **Phone first.** The app is designed for the phone first, as a mobile-first, installable web app
  (a PWA). Desktop and laptop layouts come later.

## Short-term goal: the MVP

The MVP is Milestone 3, MVP: log and plan. It covers two activities: logging workouts and planning
programs.

- **Identity first.** Sign-in through DM Auth SSO comes before the MVP features, in Milestone 2.
  Every workout and program has an owner from the start.
- **Training types.** The MVP covers strength and weights, bodyweight, and cardio and
  conditioning.
- **Exercises.** The MVP starts from a seeded exercise catalog, and you can add your own custom
  exercises.
- **Online first.** The MVP works online. Offline logging comes later.

## Long-term goals

After the MVP, DM Fitness grows in these directions:

- **Progress analytics**, in Milestone 4: see how your training progresses over time.
- **Offline and desktop**, in Milestone 5: offline logging, and desktop and laptop layouts.
- **Social and sharing**, in Milestone 6.

## Not planned

These are not planned for DM Fitness:

- AI coaching
- third-party integrations
- coaching others

These are not in the MVP. They are not ruled out for later:

- body/health tracking
- mobility training
