// Mirrors CurrentUser in contracts/auth-api.openapi.yaml (the body of GET /api/auth/me).
export type CurrentUser = { sub: string; name: string | null; email: string | null }
