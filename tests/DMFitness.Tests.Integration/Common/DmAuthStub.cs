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
///		An in-memory stand-in for DM Auth's token and revocation endpoints, installed as the primary handler of the DMAuth.AspNetCore package's named client, <see cref="DMAuth.AspNetCore.DmAuthDefaults.HttpClientName"/>.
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

	private readonly ConcurrentDictionary<string, bool> _redeemedRefreshTokens = new();

	private readonly TaskCompletionSource _refreshReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);

	private TaskCompletionSource? _refreshHold;

	private int _successfulRefreshes;

	/// <summary>
	///		Gets the access token the code exchange issues.
	/// </summary>
	public string AccessToken { get; init; } = "sentinel-access-token-3f9d";

	/// <summary>
	///		Gets the refresh token the code exchange issues.
	/// </summary>
	public string RefreshToken { get; init; } = "sentinel-refresh-token-3f9d";

	/// <summary>
	///		Gets the access token the first successful refresh issues.
	///		Each later one issues this value followed by its number, such as "-2".
	/// </summary>
	public string RotatedAccessToken { get; init; } = "rotated-access-token-3f9d";

	/// <summary>
	///		Gets the refresh token the first successful refresh issues.
	///		Each later one issues this value followed by its number, such as "-2".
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
	///		Gets the expires_in a successful refresh answers with, serialised as the JSON type of its value, or null to leave the field out.
	/// </summary>
	public object? RefreshExpiresIn { get; init; } = 3600;

	/// <summary>
	///		Gets or sets a value indicating whether a refresh token grant is answered with 400 invalid_grant, without redeeming the token.
	/// </summary>
	public bool RefusesRefresh { get; set; }

	/// <summary>
	///		Gets or sets the exception a refresh token grant raises, without redeeming the token, or null when it is answered.
	/// </summary>
	public Exception? RefreshException { get; set; }

	/// <summary>
	///		Gets a task that completes when the first refresh token grant arrives.
	/// </summary>
	public Task RefreshReceived =>
		_refreshReceived.Task;

	/// <summary>
	///		Gets the forms of the refresh token grants, in order.
	/// </summary>
	public IReadOnlyList<IReadOnlyDictionary<string, string>> RefreshRequests =>
		[
			.. _tokenRequests.Where(form =>
				form.GetValueOrDefault("grant_type") == "refresh_token")
		];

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
	///		Holds the response to every refresh token grant until <see cref="ReleaseRefreshes"/> is called.
	///		A held grant is recorded, and its token redeemed, when it arrives.
	/// </summary>
	public void HoldRefreshes() =>
		_refreshHold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>
	///		Releases the held responses.
	/// </summary>
	public void ReleaseRefreshes() =>
		_refreshHold?.TrySetResult();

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

			return form.GetValueOrDefault("grant_type") == "refresh_token"
				? await AnswerRefreshAsync(
					form,
					cancellationToken)
				: AnswerCode(form);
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
	///		Answers an authorization code grant, and refuses any other grant.
	/// </summary>
	/// <param name="form">
	///		The posted form.
	/// </param>
	/// <returns>
	///		The token response.
	/// </returns>
	private HttpResponseMessage AnswerCode(IReadOnlyDictionary<string, string> form)
	{
		if (form.GetValueOrDefault("grant_type") != "authorization_code")
		{
			return InvalidGrant();
		}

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

	/// <summary>
	///		Answers a refresh token grant. A refresh token is redeemed once: like DM Auth, the stub refuses it from then on.
	/// </summary>
	/// <param name="form">
	///		The posted form.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The token response.
	/// </returns>
	private async Task<HttpResponseMessage> AnswerRefreshAsync(
		IReadOnlyDictionary<string, string> form,
		CancellationToken cancellationToken)
	{
		_refreshReceived.TrySetResult();

		if (RefreshException is not null)
		{
			throw RefreshException;
		}

		var isGranted = !RefusesRefresh
			&& _redeemedRefreshTokens.TryAdd(
				form.GetValueOrDefault("refresh_token") ?? string.Empty,
				true);

		if (_refreshHold is not null)
		{
			await _refreshHold.Task.WaitAsync(cancellationToken);
		}

		if (!isGranted)
		{
			return InvalidGrant();
		}

		var number = Interlocked.Increment(ref _successfulRefreshes);

		var suffix = number == 1
			? string.Empty
			: $"-{number}";

		var body = new Dictionary<string, object>
		{
			["access_token"] = RotatedAccessToken + suffix,
			["token_type"] = "Bearer",
			["refresh_token"] = RotatedRefreshToken + suffix
		};

		if (RefreshExpiresIn is not null)
		{
			body["expires_in"] = RefreshExpiresIn;
		}

		return Json(
			HttpStatusCode.OK,
			body);
	}

	/// <summary>
	///		Creates the 400 invalid_grant response of a refused grant.
	/// </summary>
	/// <returns>
	///		The response.
	/// </returns>
	private static HttpResponseMessage InvalidGrant() =>
		Json(
			HttpStatusCode.BadRequest,
			new Dictionary<string, object>
			{
				["error"] = "invalid_grant"
			});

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
