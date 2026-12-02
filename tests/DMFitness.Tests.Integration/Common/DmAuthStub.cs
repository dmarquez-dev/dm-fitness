using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		An in-memory stand-in for DM Auth's token and revocation endpoints, installed as the primary handler of the API's "DmAuth" named client.
///		It records every form it receives and refuses any other request, so no test can reach a real authority.
/// </summary>
public sealed class DmAuthStub
	: HttpMessageHandler
{
	/// <summary>
	///		The authority the integration host is configured with: an RFC 2606 ".invalid" host, so any real call would fail.
	/// </summary>
	public const string Authority = "https://dm-auth.invalid";

	/// <summary>
	///		The client id the integration host is configured with.
	/// </summary>
	public const string ClientId = "dm-fitness-integration-tests";

	/// <summary>
	///		The client secret the integration host is configured with; a fixed test value, not a real secret.
	/// </summary>
	public const string ClientSecret = "integration-test-client-secret";

	/// <summary>
	///		The authorization endpoint of the static configuration.
	/// </summary>
	public const string AuthorizationEndpoint = Authority + "/connect/authorize";

	/// <summary>
	///		The token endpoint of the static configuration.
	/// </summary>
	public const string TokenEndpoint = Authority + "/connect/token";

	/// <summary>
	///		The revocation endpoint of the static configuration.
	/// </summary>
	public const string RevocationEndpoint = Authority + "/connect/revoke";

	private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048))
	{
		KeyId = "integration-test-key"
	};

	private readonly ConcurrentQueue<IReadOnlyDictionary<string, string>> _tokenRequests = new();

	private readonly ConcurrentQueue<IReadOnlyDictionary<string, string>> _revocationRequests = new();

	/// <summary>
	///		Gets the access token the code exchange issues.
	/// </summary>
	public string AccessToken { get; init; } = "sentinel-access-token-3f9d";

	/// <summary>
	///		Gets the refresh token the code exchange issues.
	/// </summary>
	public string RefreshToken { get; init; } = "sentinel-refresh-token-3f9d";

	/// <summary>
	///		Gets the access token a successful refresh issues.
	/// </summary>
	public string RotatedAccessToken { get; init; } = "rotated-access-token-3f9d";

	/// <summary>
	///		Gets the refresh token a successful refresh issues.
	/// </summary>
	public string RotatedRefreshToken { get; init; } = "rotated-refresh-token-3f9d";

	/// <summary>
	///		Gets the expires_in the code exchange answers with; a negative value issues an access token that has already expired.
	/// </summary>
	public int ExpiresIn { get; init; } = 3600;

	/// <summary>
	///		Gets the "sub" claim of the ID token.
	/// </summary>
	public string Subject { get; init; } = "user-7d41";

	/// <summary>
	///		Gets the "name" claim of the ID token.
	/// </summary>
	public string Name { get; init; } = "Dana Tester";

	/// <summary>
	///		Gets the "email" claim of the ID token.
	/// </summary>
	public string Email { get; init; } = "dana@example.test";

	/// <summary>
	///		Gets a value indicating whether a refresh token grant is answered with 400 invalid_grant.
	/// </summary>
	public bool RefusesRefresh { get; init; }

	/// <summary>
	///		Gets the status the revocation endpoint answers with.
	/// </summary>
	public HttpStatusCode RevocationStatus { get; init; } = HttpStatusCode.OK;

	/// <summary>
	///		Gets a value indicating whether the revocation endpoint is unreachable, which raises <see cref="HttpRequestException"/>.
	/// </summary>
	public bool RevocationUnreachable { get; init; }

	/// <summary>
	///		Gets or sets the nonce the next ID token carries, taken from the challenge.
	/// </summary>
	public string? Nonce { get; set; }

	/// <summary>
	///		Gets the ID token the code exchange issued, or null before it ran.
	/// </summary>
	public string? IssuedIdToken { get; private set; }

	/// <summary>
	///		Gets the forms posted to the token endpoint, in order.
	/// </summary>
	public IReadOnlyList<IReadOnlyDictionary<string, string>> TokenRequests =>
		[.. _tokenRequests];

	/// <summary>
	///		Gets the forms posted to the revocation endpoint, in order.
	/// </summary>
	public IReadOnlyList<IReadOnlyDictionary<string, string>> RevocationRequests =>
		[.. _revocationRequests];

	/// <summary>
	///		Creates the static OpenID Connect configuration the integration host trusts instead of fetching discovery.
	/// </summary>
	/// <returns>
	///		The configuration, whose signing key signs every ID token this stub issues.
	/// </returns>
	public static OpenIdConnectConfiguration CreateConfiguration()
	{
		var configuration = new OpenIdConnectConfiguration
		{
			Issuer = Authority,
			AuthorizationEndpoint = AuthorizationEndpoint,
			TokenEndpoint = TokenEndpoint,
			RevocationEndpoint = RevocationEndpoint
		};

		configuration.SigningKeys.Add(SigningKey);

		return configuration;
	}

	/// <summary>
	///		Answers the token and revocation endpoints and refuses everything else.
	/// </summary>
	/// <param name="request">
	///		The outbound request.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The stubbed response.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown for any request other than a POST to the token or revocation endpoint.
	/// </exception>
	protected override async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken)
	{
		var url = request.RequestUri?.GetLeftPart(UriPartial.Path);

		if (request.Method != HttpMethod.Post || request.Content is null)
		{
			throw new InvalidOperationException($"The DM Auth stub refuses {request.Method} {url}.");
		}

		var form = QueryHelpers
			.ParseQuery(await request.Content.ReadAsStringAsync(cancellationToken))
			.ToDictionary(
				field =>
					field.Key,
				field =>
					field.Value.ToString());

		if (url == TokenEndpoint)
		{
			_tokenRequests.Enqueue(form);

			return AnswerToken(form);
		}

		if (url == RevocationEndpoint)
		{
			_revocationRequests.Enqueue(form);

			if (RevocationUnreachable)
			{
				throw new HttpRequestException("The DM Auth stub's revocation endpoint is unreachable.");
			}

			return new HttpResponseMessage(RevocationStatus);
		}

		throw new InvalidOperationException($"The DM Auth stub refuses {request.Method} {url}.");
	}

	/// <summary>
	///		Answers an authorization code or refresh token grant.
	/// </summary>
	/// <param name="form">
	///		The posted form.
	/// </param>
	/// <returns>
	///		The token response.
	/// </returns>
	private HttpResponseMessage AnswerToken(IReadOnlyDictionary<string, string> form)
	{
		var grantType = form.GetValueOrDefault("grant_type");

		if (grantType == "authorization_code")
		{
			IssuedIdToken = CreateIdToken();

			return Json(
				HttpStatusCode.OK,
				new Dictionary<string, object>
				{
					["access_token"] = AccessToken,
					["token_type"] = "Bearer",
					["expires_in"] = ExpiresIn,
					["refresh_token"] = RefreshToken,
					["id_token"] = IssuedIdToken
				});
		}

		if (grantType == "refresh_token" && !RefusesRefresh)
		{
			return Json(
				HttpStatusCode.OK,
				new Dictionary<string, object>
				{
					["access_token"] = RotatedAccessToken,
					["token_type"] = "Bearer",
					["expires_in"] = 3600,
					["refresh_token"] = RotatedRefreshToken
				});
		}

		return Json(
			HttpStatusCode.BadRequest,
			new Dictionary<string, object>
			{
				["error"] = "invalid_grant"
			});
	}

	/// <summary>
	///		Creates an ID token signed by the key the static configuration trusts, carrying the challenge's nonce.
	/// </summary>
	/// <returns>
	///		The compact JWT.
	/// </returns>
	private string CreateIdToken()
	{
		var descriptor = new SecurityTokenDescriptor
		{
			Issuer = Authority,
			Audience = ClientId,
			Claims = new Dictionary<string, object>
			{
				["sub"] = Subject,
				["name"] = Name,
				["email"] = Email,
				["nonce"] = Nonce ?? string.Empty
			},
			SigningCredentials = new SigningCredentials(
				SigningKey,
				SecurityAlgorithms.RsaSha256)
		};

		return new JsonWebTokenHandler().CreateToken(descriptor);
	}

	/// <summary>
	///		Creates a JSON response.
	/// </summary>
	/// <param name="statusCode">
	///		The status code.
	/// </param>
	/// <param name="body">
	///		The body, serialised as JSON.
	/// </param>
	/// <returns>
	///		The response.
	/// </returns>
	private static HttpResponseMessage Json(
		HttpStatusCode statusCode,
		Dictionary<string, object> body) =>
			new(statusCode)
			{
				Content = new StringContent(
					JsonSerializer.Serialize(body),
					Encoding.UTF8,
					"application/json")
			};
}
