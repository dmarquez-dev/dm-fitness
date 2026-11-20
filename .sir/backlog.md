# Backlog

<!-- Project-level, not session-level. One line per item: the date, the session id, and the
     action in a sentence. Gate 3 appends at the end of the file. -->

2026-11-20 20261120-0335-foundation Add sign-in through DM Auth SSO to the API and the client (spec.md Not in scope routed it here); settle at the same time whether the client sends `credentials: 'include'` and the CORS policy calls `AllowCredentials`.
2026-11-20 20261120-0335-foundation Reconcile `contracts/health-api.openapi.yaml:19` ("any unhandled exception: 500") with `src/DMFitness.Web/Common/Errors/GlobalExceptionHandler.cs:46-48`, which maps `DomainException` to 400 per discipline 6.3, in the first session that adds an endpoint raising one; check with an integration test asserting 400 ProblemDetails for a `DomainException` and 500 for any other exception.
2026-11-20 20261120-0335-foundation Align `src/DMFitness.Client/src/api/client.ts:25-27` (no credentials, per the health contract) with frontend-conventions §3 and react-format §7 (`credentials: 'include'`), decided in the DM Auth SSO session: change whichever side loses, in this repo or in ../dm-conventions.
