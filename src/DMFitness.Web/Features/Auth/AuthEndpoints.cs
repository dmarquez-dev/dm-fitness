using DMAuth.AspNetCore;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Auth.Queries.GetCurrentUser;
using DMFitness.Web.Common.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Auth;

/// <summary>
///		Maps the sign-in, who-am-I and sign-out endpoints.
/// </summary>
public static class AuthEndpoints
{
	/// <summary>
	///		Maps GET /api/auth/login and POST /api/auth/logout, which are anonymous, and GET /api/auth/me, which the default-deny fallback policy protects.
	///		POST /api/auth/logout is anonymous so that it can end a session whose refresh was unavailable, which does not authenticate the request.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoints on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/api/auth")
			.WithTags("Auth");

		group
			.MapGet(
				"/login",
				LoginAsync)
			.WithName("login")
			.WithSummary("Starts sign-in. Reached by browser navigation, never by fetch. Anonymous.")
			.AllowAnonymous();

		group
			.MapGet(
				"/me",
				GetCurrentUserAsync)
			.WithName("getCurrentUser")
			.WithSummary("The signed-in user.")
			.ProducesProblem(StatusCodes.Status401Unauthorized);

		group
			.MapPost(
				"/logout",
				LogoutAsync)
			.WithName("logout")
			.WithSummary("Signs out: deletes the session cookie and revokes the saved refresh token at DM Auth.")
			.ProducesProblem(StatusCodes.Status400BadRequest)
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.AllowAnonymous();

		return app;
	}

	/// <summary>
	///		Challenges the OpenID Connect scheme, so the browser is redirected to DM Auth's authorization endpoint.
	///		After the callback the browser lands on the validated return URL; a caller that is already signed in lands there at once.
	/// </summary>
	/// <param name="returnUrl">
	///		The absolute URL to land on after sign-in, honoured only for a configured client origin.
	/// </param>
	/// <param name="httpContext">
	///		The context of the current request.
	/// </param>
	/// <param name="clientOrigins">
	///		The configured client origins.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<ChallengeHttpResult, RedirectHttpResult>> LoginAsync(
		string? returnUrl,
		HttpContext httpContext,
		ClientOrigins clientOrigins,
		CancellationToken cancellationToken)
	{
		var redirectUri = ReturnUrlPolicy.Resolve(
			returnUrl,
			clientOrigins.Values);

		var session = await httpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

		cancellationToken.ThrowIfCancellationRequested();

		if (session.Succeeded)
		{
			return TypedResults.Redirect(redirectUri);
		}

		return TypedResults.Challenge(
			new AuthenticationProperties
			{
				RedirectUri = redirectUri
			},
			[OpenIdConnectDefaults.AuthenticationScheme]);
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

	/// <summary>
	///		Ends the session through <see cref="IDmAuthSignOut"/>, which deletes the session cookie and asks DM Auth to revoke the saved refresh token.
	///		Answers 204 when the request carried a session and it was ended, including when its refresh was unavailable or the revocation failed.
	///		Answers 401 ProblemDetails titled "Sign-in is required." when the request carried no session or DM Auth refused its refresh.
	/// </summary>
	/// <param name="httpContext">
	///		The context of the current request.
	/// </param>
	/// <param name="signOut">
	///		The DMAuth.AspNetCore sign-out, which deletes the session cookie and revokes the saved refresh token at DM Auth.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	private static async Task<Results<NoContent, ProblemHttpResult>> LogoutAsync(
		HttpContext httpContext,
		IDmAuthSignOut signOut,
		CancellationToken cancellationToken)
	{
		var signedOut = await signOut.SignOutAsync(
			httpContext,
			cancellationToken);

		if (!signedOut)
		{
			return TypedResults.Problem(
				title: "Sign-in is required.",
				statusCode: StatusCodes.Status401Unauthorized);
		}

		return TypedResults.NoContent();
	}
}
