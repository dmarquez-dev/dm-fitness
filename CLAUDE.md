# CLAUDE.md

## Branching and pull requests

Every SIR session works on its own feature branch, cut from an up-to-date `main`. **The session
opens the pull request; the user reviews and merges it. Nothing is merged into or pushed to `main`
by a session.** This is sir-sdlc's PR mode (`git.integration` `"pr"`, the default), run through
`sir-closeout`; it never uses the local `merge-session` route.

A pull request's title and description never carry "Generated with Claude Code" or any other
Claude Code attribution or note.

1. **Start (spec setup, before the worktree is created):**
   - Confirm the previous session's PR is merged. Run `git fetch origin --prune`, then check that
     the previous session's branch (`branch` in `.sir/sessions/<previous id>/state.json`) is
     merged into `origin/main`, using `git branch -r --merged origin/main` or
     `gh pr list --state merged --head <branch>`. If it is not merged yet, say so and ask before
     branching, because the new branch would not contain that work. A previous Small session has
     no `state.json` and no branch of its own: confirm its commit reached `main` instead
     (`git merge-base --is-ancestor <its commit> origin/main`).
   - Bring local `main` up to date with `git pull --ff-only origin main` in the main checkout.
     Untracked copies of `.sir/` files that the merged PR now tracks block that pull. Where such
     a copy is byte-identical to the incoming file, remove it and pull again. Where it differs,
     stop and report it.
2. **Branch:** the session branch is the feature branch. The plugin names it (`<type>/<slug>`)
   and records it as `branch` in `.sir/sessions/<id>/state.json`. It is cut from the freshly
   pulled `main`, and `manifest.json`'s `baseBranch` is `main`.
3. **Commit, push and open the PR:**
   - Task commits land on the session branch as usual.
   - At Gate 3 the session records (`.sir/sessions/<id>/`, wrap's `.sir/lessons.md` and
     `.sir/log.md` appends, and any `.sir/backlog.md` change) are committed **on the feature
     branch**, through `closeout.mjs stage`, a worktree `commit-task` and `settle`, so they go
     through the PR with the code.
   - Gate 3 asks `sir-closeout`'s closeout question (push the branch, open a PR into `main`, clean
     up after it merges). On a yes, `closeout.mjs publish` pushes the branch and opens the PR.
     Then replace the generated title and body with `gh pr edit <branch> --title ... --body-file
     ...`: a Conventional Commits title and a short summary of what changed, with no Claude Code
     attribution. Pushing the feature branch and opening its PR are pre-authorised by this file.
     Pushing `main` never happens.
4. **Finish:** `closeout.mjs wait` watches for the user's merge. Once it merges, `closeout.mjs
   finish` fast-forwards `main`, removes the worktree and deletes the merged branch locally and on
   `origin`. If the wait times out first, end by giving the PR link. The next session's step 1, or
   `/sir:sir-up <id>`, then confirms the merge and runs the cleanup.

Never delete a branch whose PR has not merged.

## Build, test and run

API, from the repository root (listens on `http://localhost:5080`):

```sh
dotnet build src/DMFitness.sln
dotnet test src/DMFitness.sln
dotnet run --project src/DMFitness.Web
```

Client, with every npm command run in `src/DMFitness.Client` (dev server on
`http://localhost:5173`):

```sh
npm ci
npm run dev
npm run build
npm run lint
npm test
npm run test:e2e
```

`npm run test:e2e` needs Playwright's Chromium (`npx playwright install chromium`) and port 5173,
and stubs the API, so no backend has to run. SQL Server (`localhost\Dev`) is needed only for
`/health/ready`. The README has the prerequisites, configuration notes and the manual check.
