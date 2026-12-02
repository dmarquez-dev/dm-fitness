// frozen: 20261202-0008-dm-auth-sso, Gate 2
//
// Application-layer current-user surface. Declared and implemented (query side) by T1; consumed by T2,
// which implements ICurrentUser in the Web layer, registers it, and dispatches GetCurrentUserQuery from
// GET /api/auth/me (auth-api.openapi.yaml). Declarations only.
//
// Source-tree homes. Every type below is declared exactly once, in the T1-owned file named in its
// comment. T2 imports those namespaces and never re-declares any of them. The handler
// (GetCurrentUserQueryHandler, src/DMFitness.Application/Features/Auth/Queries/GetCurrentUser/
// GetCurrentUserQueryHandler.cs) is T1-internal: T2 reaches it only through IDispatcher.QueryAsync,
// and AddApplication registers it by its existing assembly scan (no new registration method).
//
// Semantics:
//   - ICurrentUser.Subject is the signed-in user's "sub" claim from DM Auth's ID token, or null when the
//     request has no signed-in user. Name and Email are the "name" and "email" claims, or null when the
//     claim is absent (DM Auth omits "name" when the user has no display name and "email" when the user
//     has none: ../dm-auth/src/DMAuth.Infrastructure/Services/TokenService.cs:109-116).
//   - GetCurrentUserQuery returns null when ICurrentUser.Subject is null or whitespace, and otherwise a
//     CurrentUserDto whose Sub, Name and Email equal ICurrentUser's Subject, Name and Email unchanged.
//     A query returns its DTO directly with no result wrapper (backend-conventions.md section 2,
//     Queries). The Web layer maps null to 401 ProblemDetails, not 404: the absent record here is
//     "no signed-in user", which is an authentication failure (see auth-api.openapi.yaml).
//   - CurrentUserDto flows directly to the HTTP body (backend-conventions.md section 1, Web Layer
//     Mapping); with the default web JSON options it serialises as {"sub","name","email"}.
//
// Error cases:
//   - The handler never throws for a missing user; it returns null.
//   - ICurrentUser members never throw; outside an HTTP request they return null.
//
// Lifetime: T2 registers its ICurrentUser implementation as scoped (it reads the current request).

namespace DMFitness.Application.Common.Interfaces
{
	// src/DMFitness.Application/Common/Interfaces/ICurrentUser.cs
	public interface ICurrentUser
	{
		string? Subject { get; }

		string? Name { get; }

		string? Email { get; }
	}
}

namespace DMFitness.Application.Features.Auth.Queries.GetCurrentUser
{
	using DMFitness.Application.Common.Messaging;

	// src/DMFitness.Application/Features/Auth/Queries/GetCurrentUser/GetCurrentUserQuery.cs
	public record GetCurrentUserQuery
		: IQuery<CurrentUserDto?>;

	// src/DMFitness.Application/Features/Auth/Queries/GetCurrentUser/CurrentUserDto.cs
	public record CurrentUserDto(
		string Sub,
		string? Name,
		string? Email);
}
