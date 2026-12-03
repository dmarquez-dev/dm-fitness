# CLAUDE.md

## Git and SIR sessions

Every change reaches `main` through a pull request. Nothing is committed to `main` locally and `main` is never pushed. SIR sessions run in PR mode (`git.integration: "pr"` in `.sir/config.json`): the plugin names the branch, commits the session's records on it, pushes it, opens the PR, waits for it to merge and cleans up, all under the approval asked at Gate 3. A tend runs the same way on its own branch. Merge PRs with a merge commit, never a squash or rebase, because the `.sir/` records cite commit hashes.

A pull request's title follows Conventional Commits, and its description is a short summary of what changed. Neither carries "Generated with Claude Code" or any other Claude Code attribution or note.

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
and stubs the API, so no backend has to run. SQL Server (`localhost\Dev`, or the connection string
in `DMFITNESS_TEST_SQLSERVER`) is needed by `dotnet test`, whose SQL Server integration tests fail
rather than skip without it, and by the API and `/health/ready`. Migrate and seed the database with
the `dotnet ef database update` command in the README. The README has the prerequisites,
configuration notes and the manual check.
