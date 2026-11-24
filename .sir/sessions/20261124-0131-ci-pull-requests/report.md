sir-sdlc 1.0.55 — Gate 3 report — Small

**Decisions needed:** none blocking — Gate 3 asks a disposition on 2 findings in section 4.

## 2. Acceptance criteria

- **C1** · met: `.github/workflows/ci.yml:3-14` has `pull_request: branches: [main]`, `workflow_dispatch`, a top-level `permissions` holding only `contents: read`, the concurrency group `${{ github.workflow }}-${{ github.event.pull_request.number || github.ref }}` and `cancel-in-progress: true`, confirmed from the parsed output in C4.
- **C2** · met: in `ci.yml:21-34` the api job runs on ubuntu-latest: checkout@v7, setup-dotnet@v6 with `global-json-file: global.json`, `dotnet build src/DMFitness.sln --configuration Release`, then `dotnet test ... --configuration Release --no-build`; a read of the file shows no `continue-on-error` key.
- **C3** · met: in `ci.yml:36-61` the client job runs setup-node@v7 with `node-version: 26`, `cache: npm` and `cache-dependency-path: src/DMFitness.Client/package-lock.json`, then npm ci, lint, build and test, each with `working-directory: src/DMFitness.Client`, and `test:e2e` does not appear; setup-node's `action.yml` at v7 declares `cache-dependency-path`, and nodejs.org/dist/index.json lists v26 releases.
- **C4** · met · reviewer-reproduced: the `yaml` 2.8.1 parser (strict, unique keys) re-run on ci.yml exits 0 with the expected structure, and a mis-indented control file fails it; `gh api repos/actions/{checkout,setup-dotnet,setup-node}/git/ref/tags/{v7,v6,v7}` returned `refs/tags/v7`, `refs/tags/v6` and `refs/tags/v7`.
- **C5** · met · reviewer-reproduced: the implementer's runs gave exit 0 for `dotnet build` (0 warnings, 0 errors), `npm ci`, `npm run lint` and `npm run build`; the reviewer re-ran `dotnet test src/DMFitness.sln --configuration Release --no-build` (Unit 26/26, Integration 16/16 passed) and `npm test` (2 files, 6 tests passed). The local Node was v25.2.1, not 26.
- **C6** · met: `git diff README.md` adds only lines, one `## CI` section between the dev-server note and `## Configuration`, naming `.github/workflows/ci.yml`, "every pull request into `main`" and both jobs' commands in the README's bold-lead bullet style, consistent with the workflow (Release, Node 26, no e2e, manual start).

**Human checks:** two, and neither can be made before approval, because the pull request that runs the workflow is opened by the closeout after this gate.

- **H1** · the first run on GitHub's runners (Linux, Node 26):
  1. After `publish` opens the pull request, open its Checks tab.
  2. Pass: the `api` and `client` jobs both run and finish green. Fail: either job is red or never starts.
  3. The session reads this itself with `gh pr checks <n>` while it waits for the merge, and reports the result.
- **H2** · the manual trigger:
  1. After the merge, open the repository's Actions tab and select "CI".
  2. Pass: "Run workflow" is offered (it appears only once the workflow is on `main`). Fail: no such button.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · ci · opus / opus · 1 review · 0 rounds · uncommitted
- No discipline bundle was composed: the one implementer's work was a GitHub Actions file and a README section, which the backend conventions do not cover; it followed the README's style and Gate 1's defaults.
- Change surface, against `HEAD` and scoped to the file list: `git diff --stat HEAD -- .github/workflows/ci.yml README.md` gives 1 tracked file, 9 insertions; `git status --short` shows `.github/workflows/ci.yml` untracked, which the diff cannot see, 61 lines read directly; 70 lines in all. The full diff is `git diff HEAD -- README.md` plus a read of the new file.
- Under PR mode the merge happens on GitHub after this gate, so no local merged-tree comparison applies.

## 4. Advisory findings

- correctness risks: 2
  - `README.md:14-17`, `src/DMFitness.Client/package-lock.json:2885`: C5's local client run was on Node v25.2.1, which several lockfile engine ranges exclude (`^22.22.2 || ^24.15.0 || >=26.0.0`), so the local run proves the commands pass but not on the CI Node; the first pull request run is the proof for Node 26.
  - `tests/DMFitness.Tests.Integration/Common/DMFitnessApiFactory.cs:18`: the integration factory's connection string uses `Integrated Security=True`, which SqlClient handles differently on Linux; the target is `127.0.0.1:1`, so the TCP connect should be refused before any auth attempt, but this is unverified on Linux.
- test and CI concerns: 1
  - (no `file:line`; repository settings): the workflow is not a required status check until branch protection on `main` requires `api` and `client`, so a red CI does not block a merge.
