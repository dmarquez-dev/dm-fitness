# CLAUDE.md

## Branching and pull requests

Every SIR session works on its own feature branch, cut from an up-to-date `main`. **The user
opens and merges all pull requests. Nothing is merged into or pushed to `main` by a session.**
This overrides sir-sdlc's default Gate 3 behaviour, which merges the session branch into the base
branch locally (`merge-session`), commits the session records on the base, and offers to push the
base.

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
3. **Commit and push to the feature branch:**
   - Task commits land on the session branch as usual.
   - At Gate 3, **do not run `merge-session`**. Instead, commit the session records
     (`.sir/sessions/<id>/`, plus any `.sir/backlog.md` append) **on the feature branch**, in the
     worktree, so they go through the PR with the code.
   - Gate 3's push question becomes "push the session branch to `origin`" (`git push -u origin
     <branch>`, `<branch>` from `state.json`), and its count is the commits on the branch ahead of `origin/main`. Pushing the
     feature branch is pre-authorised by this file. Pushing `main` never happens.
   - The session's `MERGED` status means "pushed for PR" in this repository.
   - Wrap (`/sir:sir-vive`) commits its `.sir/lessons.md` and `.sir/log.md` appends on the same
     feature branch and pushes it again, ideally before the PR is merged. If the PR has already
     merged, wrap runs on a new branch cut from the updated `main`, named `docs/<slug>-wrap`,
     `<slug>` being the session id's topic.
4. **Finish:** end by giving the branch name and a suggested PR title and description. Either
   confirm the PR is merged (`gh pr view <branch> --json state`, `<branch>` from `state.json`)
   or leave that check to the next
   session's step 1.

Keep the worktree until the branch is pushed, then remove it as `cleanup` normally does. Keep the
local branch until its PR has merged.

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
