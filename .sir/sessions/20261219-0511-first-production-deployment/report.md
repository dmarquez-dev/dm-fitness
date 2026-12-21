sir-sdlc 1.0.62 — Gate 3 report — Small

**Decisions needed:** none — both findings in section 4's asked groups were fixed at this gate, and every escalation was answered with no deferred action.

## 2. Acceptance criteria

- **C1** · met: the run on `main` (50870523096, commit f961c6d) has seven jobs, all `success`. Its log prints `[OK] test-migration-bundle` and `Version: 0.1.16+f961c6d`, and `git rev-list --count --first-parent f961c6d` prints 16. The criterion first said a plain `git rev-list --count`, which prints 60; it was corrected before the implementer was dispatched, because the version script counts first-parent commits by design.
- **C2** · met, on reported evidence: exit code 0 for both bootstraps. Your VM output shows a last step of `[OK] bootstrap-dmfitness`, the five variable names of step 12.6, and only `db_datareader` and `db_datawriter`. Variable names were checked, not their values.
- **C3** · met, re-run by the reviewer: version `0.1.16+f961c6d`, health and database `Healthy`, all five client headers and the API's HSTS header, the two expected 301 targets, then 200 and 404.
- **C4** · decided by human check H1: you reported that all of it worked.
- **C5** · met, on reported evidence: 876 exercises, one history row for each of the two migrations, and one Data Protection key, reading `encrypted`.
- **C6** · met, on reported evidence: after the second bootstrap, both https bindings are there and the redirect rule count is 1. Both sites also answered the reviewer over HTTPS with valid certificates.
- **C7** · decided by human check H2: you reported that DM Auth sign-in works. It comes after both bootstraps and the deploy, so it shows the state they left behind. It cannot rule out a short break in between.
- **C8** · met, amended twice (E2 and E3): `docs/roadmap.md:52` lists features 1 and 10 as done, and lines 55 to 57 say that DM Fitness has been live since 2026-12-21 and that every merge to `main` deploys. It first allowed no other file outside `.sir/` to change; it now allows `docs/deployment.md` and `README.md`, and only those three changed.
- **C9** · applied after approval: the row at `.sir/backlog.md:28` is removed. No live check failed, so no new row is needed.
- **C10** · met, added at this gate: `docs/deployment.md:694-704` defines the number as the first-parent commit count of the deployed commit and gives the command, and lines 537 and 575 use the same term. The command prints 16 for f961c6d.
- **C11** · met, added at this gate: `README.md:126` reads "the first-parent commit count of `main`", in agreement with the runbook.

**Human checks:** all done. Gate 1 listed three: the VM check, from the output you pasted, and H1 and H2, answered at this gate.

- **H1, sign-in and catalog on `https://dmfitness.dev`:** all of it worked.
- **H2, sign-in at `https://auth.dmauth.dev`:** it worked.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · documentation · opus / opus · 3 reviews · 2 rounds · not committed yet
- **Azure:** `rg-dmfitness` and its resources were created, with one custom role and the Run Command `bootstrap-dmfitness` in `rg-shared`. The bootstrap ran twice with the same parameters.
- **GitHub:** the `production` environment accepts only `main` and holds its three secrets. The ruleset `main` is active.
- **Deployment:** one CI/CD run on `main` deployed the API and the client.
- **You did:** the DNS records, the certificates, the client registration in DM Auth, its two vault secrets, and the runtime check (10.0.16).

**This gate so far:** the first card showed one finding, on the runbook, and you chose to fix it now (revision round 1). Its re-review found the same wording in the README, and you chose to fix that too (revision round 2). In the first card, C4 and C7 read `awaiting human check H1` and `awaiting human check H2`, and C8 read `met` with no other file changed.

**Amendments: 2**

- **A1** · C8 · E2: "and no other file outside .sir/ changes." became "and no file outside .sir/ changes but docs/roadmap.md and docs/deployment.md."
- **A2** · C8 · E3: the same clause now also allows README.md.

**Change surface:** 17 insertions and 8 deletions in 3 tracked files, no new files. `git diff HEAD -- docs/roadmap.md docs/deployment.md README.md` shows it. GitHub performs the merge, after this gate.

## 4. Advisory findings

**correctness risks: 2, both fixed at this gate**

- `docs/deployment.md:694` (also 537 and 575): the runbook called the version's last number the "commit count". Fixed in revision round 1.
- `README.md:125-126`: the README called it "the number of commits on `main`". Fixed in revision round 2.

**cosmetics: 1**

- `src/DMFitness.Web/Features/Version/BuildVersion.cs:7`: the example version in the doc comment, `0.1.57+62cb5a5`, pairs a real commit with a number that commit would not get. It is only an example, and it was there before this session.
