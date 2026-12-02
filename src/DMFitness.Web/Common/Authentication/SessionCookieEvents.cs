using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		The session cookie's events.
///		They refresh the saved tokens when the access token has expired, end the session when the refresh fails,
///		and answer a challenge or a forbidden request with 401 or 403 ProblemDetails instead of a redirect (ADR-007).
/// </summary>
/// <param name="tokenClient">
///		The client that redeems the refresh token.
/// </param>
/// <param name="problemDetailsService">
///		The service that writes the ProblemDetails body.
/// </param>
/// <param name="timeProvider">
///		The clock the access token's expiry is compared with.
/// </param>
/// <param name="logger">
///		The logger an ended session is written to.
/// </param>
public sealed class SessionCookieEvents(
	DmAuthTokenClient tokenClient,
	IProblemDetailsService problemDetailsService,
	TimeProvider timeProvider,
	ILogger<SessionCookieEvents> logger)
		: CookieAuthenticationEvents
{
	private const string AccessTokenName = "access_token";

	private const string RefreshTokenName = "refresh_token";

	private const string IdTokenName = "id_token";

	private const string TokenTypeName = "token_type";

	private const string ExpiresAtName = "expires_at";

	/// <summary>
	///		Refreshes the saved tokens when the saved access token has expired.
	///		On success the rotated tokens are saved and the cookie is reissued; on failure the principal is rejected and the cookie deleted.
	/// </summary>
	/// <param name="context">
	///		The validation context of the current request.
	/// </param>
	public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
	{
		var expiresAtValue = context.Properties.GetTokenValue(ExpiresAtName);

		if (!DateTimeOffset.TryParse(
			expiresAtValue,
			CultureInfo.InvariantCulture,
			DateTimeStyles.RoundtripKind,
			out var expiresAt))
		{
			return;
		}

		var now = timeProvider.GetUtcNow();

		if (expiresAt > now)
		{
			return;
		}

		var refreshToken = context.Properties.GetTokenValue(RefreshTokenName);

		var refreshed = string.IsNullOrEmpty(refreshToken)
			? null
			: await tokenClient.RefreshAsync(
				refreshToken,
				context.HttpContext.RequestAborted);

		if (refreshed is null)
		{
			logger.LogInformation(
				"The session ended because its access token expired and could not be refreshed, trace {TraceIdentifier}.",
				context.HttpContext.TraceIdentifier);

			context.RejectPrincipal();
			await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

			return;
		}

		List<AuthenticationToken> tokens =
		[
			new AuthenticationToken
			{
				Name = AccessTokenName,
				Value = refreshed.AccessToken
			},
			new AuthenticationToken
			{
				Name = RefreshTokenName,
				Value = refreshed.RefreshToken ?? refreshToken!
			}
		];

		var idToken = refreshed.IdToken ?? context.Properties.GetTokenValue(IdTokenName);

		if (!string.IsNullOrEmpty(idToken))
		{
			tokens.Add(
				new AuthenticationToken
				{
					Name = IdTokenName,
					Value = idToken
				});
		}

		var tokenType = context.Properties.GetTokenValue(TokenTypeName);

		if (!string.IsNullOrEmpty(tokenType))
		{
			tokens.Add(
				new AuthenticationToken
				{
					Name = TokenTypeName,
					Value = tokenType
				});
		}

		if (refreshed.ExpiresIn is { } expiresIn)
		{
			tokens.Add(
				new AuthenticationToken
				{
					Name = ExpiresAtName,
					Value = now
						.AddSeconds(expiresIn)
						.ToString(
							"o",
							CultureInfo.InvariantCulture)
				});
		}

		context.Properties.StoreTokens(tokens);
		context.ShouldRenew = true;
	}

	/// <summary>
	///		Answers an unauthenticated request to a protected endpoint with 401 ProblemDetails, never a redirect.
	/// </summary>
	/// <param name="context">
	///		The redirect context, whose redirect is not followed.
	/// </param>
	public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) =>
		WriteProblemAsync(
			context.HttpContext,
			StatusCodes.Status401Unauthorized,
			"Sign-in is required.");

	/// <summary>
	///		Answers a forbidden request with 403 ProblemDetails, never a redirect.
	/// </summary>
	/// <param name="context">
	///		The redirect context, whose redirect is not followed.
	/// </param>
	public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) =>
		WriteProblemAsync(
			context.HttpContext,
			StatusCodes.Status403Forbidden,
			"Access is denied.");

	/// <summary>
	///		Writes a ProblemDetails response with a status and a generic title.
	/// </summary>
	/// <param name="httpContext">
	///		The context of the current request.
	/// </param>
	/// <param name="statusCode">
	///		The status code.
	/// </param>
	/// <param name="title">
	///		The generic title.
	/// </param>
	private async Task WriteProblemAsync(
		HttpContext httpContext,
		int statusCode,
		string title)
	{
		httpContext.Response.StatusCode = statusCode;

		await problemDetailsService.WriteAsync(
			new ProblemDetailsContext
			{
				HttpContext = httpContext,
				ProblemDetails = new ProblemDetails
				{
					Status = statusCode,
					Title = title
				}
			});
	}
}
