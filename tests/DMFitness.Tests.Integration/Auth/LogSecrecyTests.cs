using System.Net;
using DMFitness.Tests.Integration.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace DMFitness.Tests.Integration.Auth;

/// <summary>
///		Covers what a refresh, a sign-out and a failed sign-in write to the logs, from every category and at every level.
/// </summary>
public class LogSecrecyTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string MePath = "/api/auth/me";

	private readonly LogRecorder _recorder = new();

	[Fact]
	public async Task Refresh_WhenGrantedThenRefused_LogsNoTokenAndNoSecret()
	{
		// Arrange
		var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);

		var stub = new DmAuthStub
		{
			ExpiresIn = -60
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(clock)
			.WithLogRecorder(_recorder);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		_recorder.Clear();

		// Act
		using var granted = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Past the 30 seconds a refresh is shared for, the old cookie redeems its spent refresh token again.
		clock.Advance(TimeSpan.FromSeconds(31));

		using var refused = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		granted.StatusCode.Should().Be(HttpStatusCode.OK);
		refused.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

		_recorder.Entries.Should().Contain(entry =>
			entry.Category.StartsWith("System.Net.Http.HttpClient.DMAuth.AspNetCore")
			&& entry.Message.Contains(DmAuthStub.TokenEndpoint));

		_recorder.Entries.Should().ContainSingle(entry =>
			entry.Category == "DMAuth.AspNetCore.Internal.DmAuthTokenClient"
			&& entry.Level == LogLevel.Warning);

		AssertNoSecrets(stub);
	}

	[Fact]
	public async Task Logout_WhenRevocationIsRefused_LogsNoTokenAndNoSecret()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			RevocationStatus = HttpStatusCode.Unauthorized
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithLogRecorder(_recorder);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		request.Headers.Add(
			"X-Requested-With",
			"XMLHttpRequest");

		_recorder.Clear();

		// Act
		using var response = await browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);

		_recorder.Entries.Should().ContainSingle(entry =>
			entry.Category == "DMAuth.AspNetCore.Internal.DmAuthTokenClient"
			&& entry.Level == LogLevel.Warning
			&& entry.Message.StartsWith("DM Auth token revocation at"));

		AssertNoSecrets(stub);
	}

	[Fact]
	public async Task Callback_WhenIdTokenHasTheWrongNonce_LogsNoTokenAndNoSecret()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			Nonce = "not-the-nonce-of-the-challenge"
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithLogRecorder(_recorder);

		using var browser = host.CreateBrowser();

		using var challenge = await browser.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		var state = SignInFlow.AuthorizationQuery(challenge)["state"].ToString();

		_recorder.Clear();

		// Act
		using var callback = await browser.GetAsync(
			SignInFlow.CallbackPath + "?code=integration-test-code&state=" + Uri.EscapeDataString(state),
			TestContext.Current.CancellationToken);

		// Assert
		stub.IssuedIdToken.Should().NotBeNull();

		_recorder.Entries.Should().ContainSingle(entry =>
			entry.Category == "DMAuth.AspNetCore.Internal.DmAuthSignInFailureRedirect"
			&& entry.Level == LogLevel.Warning);

		AssertNoSecrets(stub);
	}

	private void AssertNoSecrets(DmAuthStub stub)
	{
		string[] secrets =
		[
			stub.AccessToken,
			stub.RefreshToken,
			stub.RotatedAccessToken,
			stub.RotatedRefreshToken,
			DmAuthStub.ClientSecret
		];

		foreach (var secret in secrets)
		{
			_recorder.Entries.Should().NotContain(entry =>
				entry.Text.Contains(secret));
		}
	}
}
