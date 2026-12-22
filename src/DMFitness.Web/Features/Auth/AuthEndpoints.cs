using DMAuth.AspNetCore;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Auth.Queries.GetCurrentUser;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Auth;

/// <summary>
///		Maps the sign-in, who-am-I and sign-out endpoints.
///		Sign-in and sign-out are the DMAuth.AspNetCore package's endpoints, and who-am-I is the API's own.
/// </summary>
public static class AuthEndpoints
{
	/// <summary>
	///		Maps the DMAuth.AspNetCore package's GET /api/auth/login and POST /api/auth/logout on the route group /api, and GET /api/auth/me, all tagged Auth.
	///		The package's two endpoints are anonymous, so the default-deny fallback policy cannot turn them into challenges, and the fallback policy protects GET /api/auth/me.
	///		GET /api/auth/login honours a local return URL, which lands on the API's own origin, and an absolute one on a client origin; anything else lands on / of the API's origin.
	///		POST /api/auth/logout requires the header X-Requested-With: XMLHttpRequest, which the app-wide anti-forgery check enforces first, and answers 204 when it ended a session or 401 with no body when there was none.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoints on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
	{
		app
			.MapGroup("/api")
			.MapDmAuthEndpoints()
			.WithTags("Auth");

		var group = app
			.MapGroup("/api/auth")
			.WithTags("Auth");

		group
			.MapGet(
				"/me",
				GetCurrentUserAsync)
			.WithName("getCurrentUser")
			.WithSummary("The signed-in user.")
			.ProducesProblem(StatusCodes.Status401Unauthorized);

		return app;
	}

	/// <summary>
	///		Dispatches <see cref="GetCurrentUserQuery"/> and returns the signed-in user, or 401 ProblemDetails when there is none.
	/// </summary>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<Ok<CurrentUserDto>, ProblemHttpResult>> GetCurrentUserAsync(
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var currentUser = await dispatcher.QueryAsync(
			new GetCurrentUserQuery(),
			cancellationToken);

		if (currentUser is null)
		{
			return TypedResults.Problem(
				detail: "Sign-in is required.",
				statusCode: StatusCodes.Status401Unauthorized);
		}

		return TypedResults.Ok(currentUser);
	}
}
