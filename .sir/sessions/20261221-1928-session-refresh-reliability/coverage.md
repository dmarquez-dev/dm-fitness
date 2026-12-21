# Coverage

Criteria are numbered in the order they appear in T1's `acceptance` array in `manifest.json`.

## Definition of done

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. Two concurrent requests with one expired session send one refresh grant, and both answer 200 | T1 (criteria 1, 2) | covered | met |
| 2. A request with the old cookie within 30 seconds answers 200, with no second grant and the rotated tokens in its cookie | T1 (criteria 3, 4) | covered | met |
| 3. Aborting the request that started a refresh does not fail another request waiting on it | T1 (criteria 5, 10) | covered | met |
| 4. A shared result is dropped after 30 seconds without another request; a failed refresh is dropped at once | T1 (criteria 6, 7, 8, 9) | covered | met |
| 5. No log entry holds a token or the client secret | T1 (criteria 12, 13, 14) | covered | met |
| 6. A missing or unparsable `expires_at` is refreshed on the next request | T1 (criteria 15, 16) | covered | met |
| 7. A refresh response with no `expires_in` gives a 5-minute `expires_at` | T1 (criteria 17, 18) | covered | met |
| 8. A denied or otherwise failed sign-in redirects to the first client origin's root and is logged as a warning | T1 (criteria 19, 20, 21) | covered | met |
| 9. The revocation request carries the client id and secret | T1 (criterion 22) | covered | met |
| 10. `docs/deployment.md` sections 14 and 11.4 describe the new behaviour | T1 (criteria 27, 28, 29) | covered | met |
| 11. The build has 0 warnings and 0 errors, and the full test suite passes | T1 (criteria 30, 31) | covered | met |
| 12. The backlog rows are removed, reworded and added | orchestrator: the backlog is edited at Gate 3, after the task is done | uncovered; the orchestrator's. Evidence: the diff of `.sir/backlog.md`, recorded in the Gate 3 report | applied after approval |
| 13. Human check: still signed in after returning to Exercises once the token has expired | none: only a person can observe it | uncovered; human check, made by the user at Gate 3 | met: H1 passed, against the API run from the session worktree at `76c1aba`, a DM Auth copy of `10ee85f` started with `--Jwt:AccessTokenExpiryMinutes=1`, and DM Fitness registered again in the local DM Auth |
| 14. Human check: denying consent at DM Auth lands on the DM Fitness home page | none: only a person can observe it | uncovered; human check, made by the user at Gate 3 | met: H2 passed, in the same setup as H1, by denying consent on the first sign-in with the new registration |

## Contract operations

No contracts: one task owns both sides of every interface.

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
