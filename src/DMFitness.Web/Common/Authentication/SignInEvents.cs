using DMFitness.Web.Common.Configuration;
using DMFitness.Web.Features.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		The OpenID Connect sign-in's events.
///		They end a denied or failed sign-in on the client's home page, signed out, instead of on an error page the user can do nothing about.
/// </summary>
/// <param name="clientOrigins">
///		The configured client origins, whose first entry is the client the browser returns to.
/// </param>
/// <param name="logger">
///		The logger a failed sign-in is written to.
/// </param>
public sealed class SignInEvents(
	ClientOrigins clientOrigins,
	ILogger<SignInEvents> logger)
		: OpenIdConnectEvents
{
	/// <summary>
	///		Logs a failed sign-in callback and redirects the browser to the root of the first client origin.
	///		The failure is logged here because it no longer reaches the global exception handler.
	/// </summary>
	/// <param name="context">
	///		The context of the failed callback.
	/// </param>
	public override Task RemoteFailure(RemoteFailureContext context)
	{
		logger.LogWarning(
			context.Failure,
			"Sign-in through DM Auth failed, trace {TraceIdentifier}.",
			context.HttpContext.TraceIdentifier);

		context.Response.Redirect(
			ReturnUrlPolicy.Resolve(
				null,
				clientOrigins.Values));
		context.HandleResponse();

		return Task.CompletedTask;
	}
}
