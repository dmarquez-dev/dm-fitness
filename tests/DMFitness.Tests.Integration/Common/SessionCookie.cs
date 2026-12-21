using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DmAuthRegistration = DMFitness.Web.Common.Authentication.AuthenticationServiceCollectionExtensions;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Reads and writes the encrypted session cookie with the host's own keys, so a test can inspect or shape the session it holds.
/// </summary>
public static class SessionCookie
{
	/// <summary>
	///		Reads the tokens in the session cookie a response sets.
	/// </summary>
	/// <param name="host">
	///		The host that set the cookie.
	/// </param>
	/// <param name="response">
	///		The response, which sets exactly one session cookie.
	/// </param>
	/// <returns>
	///		The saved tokens by name, such as "access_token" and "expires_at".
	/// </returns>
	public static IReadOnlyDictionary<string, string> ReadTokens(
		WebApplicationFactory<Program> host,
		HttpResponseMessage response) =>
			ReadTicket(
				host,
				response)
				.Properties
				.GetTokens()
				.ToDictionary(
					token =>
						token.Name,
					token =>
						token.Value);

	/// <summary>
	///		Rebuilds the session cookie a response sets with another "expires_at".
	/// </summary>
	/// <param name="host">
	///		The host that set the cookie.
	/// </param>
	/// <param name="response">
	///		The response, which sets exactly one session cookie.
	/// </param>
	/// <param name="expiresAt">
	///		The "expires_at" to save, or null to leave it out.
	/// </param>
	/// <returns>
	///		The cookie as a request sends it: "name=value".
	/// </returns>
	public static string WithExpiresAt(
		WebApplicationFactory<Program> host,
		HttpResponseMessage response,
		string? expiresAt)
	{
		var ticket = ReadTicket(
			host,
			response);

		var tokens = ticket.Properties
			.GetTokens()
			.Where(token =>
				token.Name != "expires_at")
			.ToList();

		if (expiresAt is not null)
		{
			tokens.Add(
				new AuthenticationToken
				{
					Name = "expires_at",
					Value = expiresAt
				});
		}

		ticket.Properties.StoreTokens(tokens);

		return $"{DmAuthRegistration.SessionCookieName}={TicketFormat(host).Protect(ticket)}";
	}

	/// <summary>
	///		Decrypts the session cookie a response sets.
	/// </summary>
	/// <param name="host">
	///		The host that set the cookie.
	/// </param>
	/// <param name="response">
	///		The response, which sets exactly one session cookie.
	/// </param>
	/// <returns>
	///		The authentication ticket.
	/// </returns>
	private static AuthenticationTicket ReadTicket(
		WebApplicationFactory<Program> host,
		HttpResponseMessage response)
	{
		var prefix = DmAuthRegistration.SessionCookieName + "=";

		var cookie = SignInFlow.SetCookies(response).Should().ContainSingle(setCookie =>
			setCookie.StartsWith(prefix))
			.Subject;

		var ticket = TicketFormat(host).Unprotect(cookie.Split(';')[0][prefix.Length..]);

		return ticket.Should().NotBeNull().And.Subject.As<AuthenticationTicket>();
	}

	/// <summary>
	///		Returns the format the host encrypts its session cookie with.
	/// </summary>
	/// <param name="host">
	///		The host.
	/// </param>
	/// <returns>
	///		The ticket format.
	/// </returns>
	private static ISecureDataFormat<AuthenticationTicket> TicketFormat(WebApplicationFactory<Program> host) =>
		host.Services
			.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
			.Get(CookieAuthenticationDefaults.AuthenticationScheme)
			.TicketDataFormat;
}
