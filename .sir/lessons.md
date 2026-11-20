# Lessons

<!-- Project-level, not session-level. One line per lesson, appended at wrap: the date, the
     session id, the kind ([project], [framework] or [harness]) and the lesson in a sentence,
     with an optional ` (anchor: <path>)` naming the repository file it is about. -->

2026-11-20 20261120-0335-foundation [framework] A dispatch brief stated T2 had 11 criteria when manifest.json held 12; count a task's criteria with a command over manifest.json (`node -e` on `tasks[i].acceptance.length`) before writing the number into a brief.
2026-11-20 20261120-0335-foundation [framework] The implement phase wrote no `REVIEW` line for T4's first review and went straight to its commit dispatch, and `log.md` is append-only, so the gap could not be filled later; write the `REVIEW` line the moment a review returns, before any other dispatch.
2026-11-20 20261120-0335-foundation [project] Under this repository's feature-branch rule the Gate 3 artifact commit is made in the worktree, so `cleanup` and the branch check run after the push and their results cannot land on the `commit-artifacts` log line; record them in the exit summary, and expect `git worktree remove` to deregister the worktree but leave its folder (it failed with "Invalid argument" while build output and `node_modules` remained). (anchor: CLAUDE.md)
2026-11-20 20261120-0335-foundation [project] After a session PR merges, the main checkout's untracked `.sir/sessions/<id>/` copy blocks `git pull --ff-only`; prove each file byte-identical by comparing `git hash-object --no-filters <file>` with its blob id from `git ls-tree -r origin/main -- .sir`, check the comparison fails on a known-different file, then `git clean -f -d -- .sir/sessions/<id>` and pull. (anchor: CLAUDE.md)
2026-11-20 20261120-0335-foundation [harness] In Git Bash, `git cat-file -e "origin/main:.sir/<path>"` reported every one of 23 files missing although `git ls-tree` listed them all at that ref, while `git show 0945b6b:src/<path>` worked earlier in the same session; when a `ref:path` lookup returns nothing for files a tree listing shows, compare blob ids from `git ls-tree` instead.
