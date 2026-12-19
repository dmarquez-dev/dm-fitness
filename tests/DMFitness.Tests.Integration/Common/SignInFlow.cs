using Microsoft.AspNetCore.WebUtilities;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Drives the sign-in round trip in memory: the challenge from GET /api/auth/login, then the DM Auth callback to /signin-oidc with the challenge's state.
///		The stub's token endpoint answers the code exchange with an ID token carrying the challenge's nonce.
/// </summary>
public static class SignInFlow
{
	/// <summary>
	///		The path of the OpenID Connect callback.
	/// </summary>
	public const string CallbackPath = "/signin-oidc";

	/// <summary>
	///		Signs in through the stubbed DM Auth.
	/// </summary>
	/// <param name="browser">
	///		A client that keeps cookies and does not follow redirects.
	/// </param>
	/// <param name="stub">
	///		The stub that answers the host's calls to DM Auth.
	/// </param>
	/// <param name="returnUrl">
	///		The return URL sent to the sign-in endpoint.
	/// </param>
	/// <returns>
	///		The challenge and callback responses, which the caller disposes.
	/// </returns>
	public static async Task<SignInRound> SignInAsync(
		HttpClient browser,
		DmAuthStub stub,
		string returnUrl = "http://localhost:5173/")
	{
		var cancellationToken = TestContext.Current.CancellationToken;

		var challenge = await browser.GetAsync(
			"/api/auth/login?returnUrl=" + Uri.EscapeDataString(returnUrl),
			cancellationToken);

		var query = AuthorizationQuery(challenge);

		stub.Nonce = query["nonce"];

		var callback = await browser.GetAsync(
			CallbackPath + "?code=integration-test-code&state=" + Uri.EscapeDataString(query["state"].ToString()),
			cancellationToken);

		return new SignInRound(
			challenge,
			callback);
	}

	/// <summary>
	///		Parses the query of the authorization redirect a challenge answered with.
	/// </summary>
	/// <param name="challenge">
	///		The challenge response.
	/// </param>
	/// <returns>
	///		The query parameters.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the response carries no Location.
	/// </exception>
	public static Dictionary<string, Microsoft.Extensions.Primitives.StringValues> AuthorizationQuery(HttpResponseMessage challenge)
	{
		var location = challenge.Headers.Location
			?? throw new InvalidOperationException($"The challenge answered {(int)challenge.StatusCode} with no Location.");

		return QueryHelpers.ParseQuery(location.Query);
	}

	/// <summary>
	///		Returns every Set-Cookie header of a response.
	/// </summary>
	/// <param name="response">
	///		The response.
	/// </param>
	/// <returns>
	///		The Set-Cookie values, empty when there are none.
	/// </returns>
	public static IReadOnlyList<string> SetCookies(HttpResponseMessage response) =>
		response.Headers.TryGetValues(
			"Set-Cookie",
			out var values)
			? [.. values]
			: [];

	/// <summary>
	///		Sends GET <paramref name="path"/> with every cookie <paramref name="cookieSource"/> set, whatever their attributes.
	///		A browser would withhold a Secure cookie over http, or a cookie from another host; this does not.
	/// </summary>
	/// <param name="client">
	///		A client that keeps no cookies of its own.
	/// </param>
	/// <param name="path">
	///		The path and query to request.
	/// </param>
	/// <param name="cookieSource">
	///		The response whose cookies are sent.
	/// </param>
	/// <returns>
	///		The response, which the caller disposes.
	/// </returns>
	public static async Task<HttpResponseMessage> GetWithCookiesOfAsync(
		HttpClient client,
		string path,
		HttpResponseMessage cookieSource)
	{
		var cookies = SetCookies(cookieSource)
			.Select(cookie =>
				cookie.Split(';')[0]);

		using var request = new HttpRequestMessage(
			HttpMethod.Get,
			path);

		request.Headers.Add(
			"Cookie",
			string.Join(
				"; ",
				cookies));

		return await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Returns the attributes of a Set-Cookie value, lower-cased, without the name and value, so an attribute check cannot match the encrypted value.
	/// </summary>
	/// <param name="setCookie">
	///		The Set-Cookie value.
	/// </param>
	/// <returns>
	///		The attributes, such as "httponly", "samesite=lax" and "path=/".
	/// </returns>
	public static IReadOnlyList<string> CookieAttributes(string setCookie) =>
		[
			.. setCookie
				.Split(';')
				.Skip(1)
				.Select(attribute =>
					attribute
						.Trim()
						.ToLowerInvariant())
		];
}
