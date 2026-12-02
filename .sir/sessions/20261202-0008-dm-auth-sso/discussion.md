# DM Auth SSO sign-in

Add sign-in through DM Auth SSO to the DM Fitness API and client, so every request has a signed-in
owner, and settle the client's credentials mode and the CORS policy with it. This is roadmap
Milestone 2 item 2 (`docs/roadmap.md:37-39`) and `.sir/backlog.md` line 6; line 8 is closed by
the same decision.

## Context

- Milestone 2 item 1 (CI on pull requests) merged in PR #7 (`c9e0489`), so item 2 is next. Of the
  Milestone 3 backlog rows, lines 10, 12, 14, 15 and 16 name the signed-in user and line 11 a
  per-user record, so identity precedes them, as the roadmap orders it.
- DM Auth is the user's own OAuth 2.0 + OpenID Connect authorization server, a sibling repository
  at `../dm-auth` (`../dm-auth/README.md`). Authorization Code with PKCE (S256) is mandatory for
  every client; it issues RSA-signed JWT access tokens (15 min), OIDC ID tokens and rotating
  refresh tokens (scope `offline_access`); scopes `openid`, `profile`, `email`, `offline_access`;
  discovery at `/.well-known/openid-configuration`, JWKS, `/connect/authorize`, `/connect/token`,
  `/connect/revoke`, `/connect/userinfo`. Clients are registered through its `/api/clients`
  dashboard API, and client secrets are shown once at creation, so confidential clients exist.
  Locally it runs at `https://localhost:7259`; its seed data has a test user and a public
  `test_client`.
- The DM Fitness client calls the API cross-origin: Vite on `http://localhost:5173`, the API on
  `http://localhost:5080`, no Vite proxy (`src/DMFitness.Client/vite.config.ts` has none). The
  fetch wrapper sends no credentials (`src/DMFitness.Client/src/api/client.ts:25-27`), per the
  foundation's health contract. dm-conventions says the wrapper sends `credentials: 'include'`
  (`../dm-conventions/frontend/frontend-conventions.md:106`, `../dm-conventions/frontend/react-format.md:225`).
- PR mode, `gh` ready (preflight at `c9e0489`). Auto-memory override line at
  `memory/conventions-must-match-best-practice.md:18`; this session follows the plugin's closeout.
  Per that memory, any change to `../dm-conventions` lands on a branch there and the user opens
  and merges its PR.

## Decisions

- **Track: Standard** (user, Gate 1). Branch `feat/dm-auth-sso`.
- **E1, how the browser holds the sign-in: backend-for-frontend** (user deferred to best/common
  practice at Gate 1; resolved by the session on that instruction). The API is a confidential
  OIDC client of DM Auth (Authorization Code + PKCE, client secret from configuration / Key
  Vault), keeps the session in an HttpOnly, Secure-where-HTTPS, SameSite cookie, and no token
  reaches JavaScript. The client sends `credentials: 'include'`, and the API's CORS policy calls
  `AllowCredentials` with explicitly named origins (never a wildcard). Basis: the IETF draft
  "OAuth 2.0 for Browser-Based Applications" ranks the BFF pattern as the most secure
  architecture for browser apps with a backend, and Microsoft's ASP.NET Core guidance follows
  it; it also matches dm-conventions as written, so backlog line 8 is settled in favour of the
  conventions and `client.ts` changes here, with no dm-conventions change.
- Cookie-session protections the spec must carry: CSRF protection on state-changing requests
  (SameSite plus an anti-forgery or custom-header check), cookie lifetime tied to DM Auth's
  tokens, and the API refreshing the access token server-side with `offline_access` when it
  needs to call DM Auth.
- Same-site constraint for deployment: the cookie works cross-origin in development because
  `localhost:5173` and `localhost:5080` are the same site; the Azure deployment (Milestone 3
  item 10) must serve the client and API on the same site (or the API behind the client's
  origin). Record it where the deployment session will read it.
- Scopes: `openid profile email offline_access`.
- Endpoints are protected by default; `/health` and `/health/ready` stay anonymous. The API
  exposes sign-in, sign-out and a who-am-I endpoint (sub, name, email) the client calls to learn
  its state; handlers reach the signed-in user through an Application-layer current-user
  abstraction.
- Client: sign-in and sign-out, signed-in/signed-out state, and a protected-route guard,
  mobile-first and WCAG 2.2 AA.
- Configuration: DM Auth authority and client id in appsettings, the client secret in Key Vault
  / user secrets; README steps for registering a DM Fitness client in a local DM Auth.
- Tests: unit, integration, Vitest and Playwright, with DM Auth stubbed so CI needs no live DM
  Auth. Human check: one manual sign-in round trip against a local DM Auth.
- **Default, not changed at Gate 1:** no change to the dm-auth repository in this session.
- **Default, not changed at Gate 1:** backlog line 7 (health contract 500 vs `DomainException`
  400) stays open, since this session adds no endpoint raising a `DomainException`.
- Dispatch defaults: opus for implementation and review, haiku for git.
