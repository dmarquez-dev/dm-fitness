using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		Calls DM Auth's token and revocation endpoints for the refresh and sign-out paths.
///		Both endpoints come from the OpenID Connect handler's configuration, and every call goes through the "DmAuth" named client, which carries the timeout.
///		No token or secret is ever logged.
/// </summary>
/// <param name="httpClientFactory">
///		The factory that creates the "DmAuth" named client.
/// </param>
/// <param name="openIdConnectOptions">
///		The OpenID Connect handler's options, which hold the client credentials and the configuration manager.
/// </param>
/// <param name="timeProvider">
///		The clock the expiry of refreshed tokens is computed with.
/// </param>
/// <param name="logger">
///		The logger failed calls are written to.
/// </param>
public sealed class DmAuthTokenClient(
	IHttpClientFactory httpClientFactory,
	IOptionsMonitor<OpenIdConnectOptions> openIdConnectOptions,
	TimeProvider timeProvider,
	ILogger<DmAuthTokenClient> logger)
{
	/// <summary>
	///		The name of the HTTP client every call to DM Auth goes through.
	/// </summary>
	public const string HttpClientName = "DmAuth";

	// Shorter than DM Auth's own default of 15 minutes, so a wrong guess costs one extra refresh and not a request with an expired token.
	private static readonly TimeSpan DefaultAccessTokenLifetime = TimeSpan.FromMinutes(5);

	/// <summary>
	///		Redeems a refresh token at the token endpoint, authenticating the client with client_secret_post.
	/// </summary>
	/// <param name="refreshToken">
	///		The refresh token saved in the session.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The rotated tokens, or null when DM Auth refused the grant or could not be reached.
	/// </returns>
	public async Task<RefreshedTokens?> RefreshAsync(
		string refreshToken,
		CancellationToken cancellationToken)
	{
		var options = openIdConnectOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);

		try
		{
			var configuration = await GetConfigurationAsync(
				options,
				cancellationToken);

			using var content = new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["grant_type"] = "refresh_token",
				["refresh_token"] = refreshToken,
				["client_id"] = options.ClientId ?? string.Empty,
				["client_secret"] = options.ClientSecret ?? string.Empty
			});

			var client = httpClientFactory.CreateClient(HttpClientName);

			using var response = await client.PostAsync(
				configuration.TokenEndpoint,
				content,
				cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				logger.LogWarning(
					"Token refresh at {TokenEndpoint} was refused with status {StatusCode}.",
					configuration.TokenEndpoint,
					(int)response.StatusCode);

				return null;
			}

			await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);

			using var document = await JsonDocument.ParseAsync(
				body,
				cancellationToken: cancellationToken);

			return ReadTokens(document.RootElement);
		}
		catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException || IsTimeout(exception, cancellationToken))
		{
			// An unreachable, slow or malformed DM Auth is an expected failure here: the session ends and the request is answered as signed out.
			logger.LogWarning(
				exception,
				"Token refresh at DM Auth {Authority} failed.",
				options.Authority);

			return null;
		}
	}

	/// <summary>
	///		Asks the revocation endpoint (RFC 7009) to revoke a refresh token, sent as the form field "token", authenticating the client with client_secret_post.
	///		A refused or failed revocation is logged and does not throw, because sign-out must complete without it.
	///		Only the caller's own cancellation propagates.
	/// </summary>
	/// <param name="refreshToken">
	///		The refresh token saved in the session.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		True when DM Auth answered with a success status; otherwise false.
	/// </returns>
	public async Task<bool> RevokeAsync(
		string refreshToken,
		CancellationToken cancellationToken)
	{
		var options = openIdConnectOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);

		try
		{
			var configuration = await GetConfigurationAsync(
				options,
				cancellationToken);

			if (string.IsNullOrWhiteSpace(configuration.RevocationEndpoint))
			{
				logger.LogWarning(
					"DM Auth {Authority} names no revocation endpoint, so the refresh token was not revoked.",
					options.Authority);

				return false;
			}

			using var content = new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["token"] = refreshToken,
				["client_id"] = options.ClientId ?? string.Empty,
				["client_secret"] = options.ClientSecret ?? string.Empty
			});

			var client = httpClientFactory.CreateClient(HttpClientName);

			using var response = await client.PostAsync(
				configuration.RevocationEndpoint,
				content,
				cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				logger.LogWarning(
					"Token revocation at {RevocationEndpoint} was refused with status {StatusCode}.",
					configuration.RevocationEndpoint,
					(int)response.StatusCode);

				return false;
			}

			return true;
		}
		catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
		{
			// Sign-out deletes the session whatever DM Auth answers (contract: a failed or unreachable revocation still answers 204),
			// so any failure of the revocation call is logged rather than raised.
			logger.LogWarning(
				exception,
				"Token revocation at DM Auth {Authority} failed.",
				options.Authority);

			return false;
		}
	}

	/// <summary>
	///		Reads DM Auth's configuration through the handler's configuration manager, which caches it.
	/// </summary>
	/// <param name="options">
	///		The OpenID Connect handler's options.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The configuration.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the handler has no configuration manager, or when the configuration cannot be obtained.
	/// </exception>
	private static async Task<OpenIdConnectConfiguration> GetConfigurationAsync(
		OpenIdConnectOptions options,
		CancellationToken cancellationToken)
	{
		if (options.ConfigurationManager is null)
		{
			throw new InvalidOperationException("The OpenID Connect handler has no configuration manager.");
		}

		return await options.ConfigurationManager.GetConfigurationAsync(cancellationToken);
	}

	/// <summary>
	///		Tells a client timeout apart from the caller's own cancellation, which still propagates.
	/// </summary>
	/// <param name="exception">
	///		The exception the call raised.
	/// </param>
	/// <param name="cancellationToken">
	///		The caller's token.
	/// </param>
	/// <returns>
	///		True when the call was cancelled by the client's timeout rather than by the caller.
	/// </returns>
	private static bool IsTimeout(
		Exception exception,
		CancellationToken cancellationToken) =>
			exception is TaskCanceledException && !cancellationToken.IsCancellationRequested;

	/// <summary>
	///		Reads the token response body.
	///		An expires_in that is absent or not an integer counts as <see cref="DefaultAccessTokenLifetime"/>, so the session always has an expiry and keeps refreshing.
	/// </summary>
	/// <param name="root">
	///		The JSON object DM Auth returned.
	/// </param>
	/// <returns>
	///		The tokens, or null when the body carries no access token.
	/// </returns>
	private RefreshedTokens? ReadTokens(JsonElement root)
	{
		var accessToken = ReadString(
			root,
			"access_token");

		if (string.IsNullOrEmpty(accessToken))
		{
			return null;
		}

		var lifetime = root.TryGetProperty(
			"expires_in",
			out var expiresInElement)
			&& expiresInElement.ValueKind == JsonValueKind.Number
			&& expiresInElement.TryGetInt32(out var seconds)
				? TimeSpan.FromSeconds(seconds)
				: DefaultAccessTokenLifetime;

		return new RefreshedTokens(
			accessToken,
			ReadString(
				root,
				"refresh_token"),
			ReadString(
				root,
				"id_token"),
			timeProvider.GetUtcNow() + lifetime);
	}

	/// <summary>
	///		Reads a string property, or null when it is absent or not a string.
	/// </summary>
	/// <param name="root">
	///		The JSON object.
	/// </param>
	/// <param name="name">
	///		The property name.
	/// </param>
	/// <returns>
	///		The value, or null.
	/// </returns>
	private static string? ReadString(
		JsonElement root,
		string name) =>
			root.TryGetProperty(
				name,
				out var element)
			&& element.ValueKind == JsonValueKind.String
				? element.GetString()
				: null;
}
