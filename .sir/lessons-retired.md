# Retired lessons

<!-- Lessons that stopped being true, kept for a while in case a session meets the trap
     again. One line per retired lesson: the original `lessons.md` line verbatim, then
     ` — retired <YYYY-MM-DD> after <session id>: <reason>; evidence: <command or file:line>`.
     `<session id>` is the last wrapped session at the time of retirement, or `none`
     when `.sir/log.md` has no session line; a line retired `after none` never purges.

     Purge rule: a line is deleted once `upkeep.retiredRetentionSessions` wrapped
     sessions have run after `<session id>`; tend lines do not count.

     Restore rule: if a session meets a trap a retired lesson describes, wrap moves
     the line back to `lessons.md` with ` [restored <YYYY-MM-DD> <session id>]`
     instead of writing a new lesson. Check by grepping this file for the lesson's
     anchor before appending.

     Never create this file empty: it is made on the first retirement, and only then. -->

<!-- Example: 2026-10-26 20261026-1238-oauth-login [project] The token cache lives in `src/auth/cache.ts`. — retired 2026-11-18 after 20261117-0900-cache-move: the cache moved to `src/session/cache.ts`; evidence: git log --diff-filter=D -- src/auth/cache.ts -->

2026-11-20 20261120-0335-foundation [framework] A dispatch brief stated T2 had 11 criteria when manifest.json held 12; count a task's criteria with a command over manifest.json (`node -e` on `tasks[i].acceptance.length`) before writing the number into a brief. — retired 2026-12-02 after 20261202-0008-dm-auth-sso: redundant-plugin: the implement skill now requires every count in a brief to be read off manifest.json; evidence: plugin:skills/sir-phase-implement/SKILL.md:43
2026-11-20 20261120-0335-foundation [project] Under this repository's feature-branch rule the Gate 3 artifact commit is made in the worktree, so `cleanup` and the branch check run after the push and their results cannot land on the `commit-artifacts` log line; record them in the exit summary, and expect `git worktree remove` to deregister the worktree but leave its folder (it failed with "Invalid argument" while build output and `node_modules` remained). (anchor: CLAUDE.md) — retired 2026-12-02 after 20261202-0008-dm-auth-sso: redundant-plugin: under PR mode finish removes the worktree and branch after the merge, and the review skill covers a worktree folder left on disk; evidence: plugin:skills/sir-closeout/SKILL.md:173
2026-11-20 20261120-0335-foundation [project] After a session PR merges, the main checkout's untracked `.sir/sessions/<id>/` copy blocks `git pull --ff-only`; prove each file byte-identical by comparing `git hash-object --no-filters <file>` with its blob id from `git ls-tree -r origin/main -- .sir`, check the comparison fails on a known-different file, then `git clean -f -d -- .sir/sessions/<id>` and pull. (anchor: CLAUDE.md) — retired 2026-12-02 after 20261202-0008-dm-auth-sso: redundant-plugin: closeout.mjs settle removes the session directory from the main checkout after a blob-identical check, before finish pulls; evidence: plugin:scripts/closeout.mjs:695
2026-11-23 20261123-0700-product-vision [framework] closeout.mjs stage copies a project-level .sir file from the main checkout into the worktree whenever the main copy differs from main HEAD, so on a branch whose tasks edited .sir/backlog.md, a Gate 3 edit to the main checkout copy would overwrite the branch rows; make any such edit in the worktree copy instead. (anchor: plugin:scripts/closeout.mjs) — retired 2026-12-02 after 20261202-0008-dm-auth-sso: redundant-plugin: closeout.mjs stage copies a project file only where the worktree copy has not moved from the fork point, and otherwise three-way merges it; evidence: plugin:scripts/closeout.mjs:640
