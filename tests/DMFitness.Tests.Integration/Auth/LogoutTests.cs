using System.Net;
using System.Text.Json;
using AwesomeAssertions.Execution;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;
using Microsoft.Extensions.Time.Testing;

namespace DMFitness.Tests.Integration.Auth;

public class LogoutTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string MePath = "/api/auth/me";

	// A negative expires_in saves an access token that has already expired, so the next request refreshes it.
	private const int AlreadyExpired = -60;

	[Fact]
	public async Task Logout_WithSession_DeletesSessionCookieAndRevokesRefreshToken()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);
		AssertSessionCookieDeleted(response);

		stub.RevocationRequests.Should().ContainSingle()
			.Which["token"].Should().Be(stub.RefreshToken);
	}

	[Fact]
	public async Task Logout_WithSession_SendsClientCredentialsWithTheRevocation()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		stub.RevocationRequests.Should().ContainSingle()
			.Which.Should().BeEquivalentTo(
				new Dictionary<string, string>
				{
					["token"] = stub.RefreshToken,
					["client_id"] = DmAuthStub.ClientId,
					["client_secret"] = DmAuthStub.ClientSecret
				});
	}

	[Fact]
	public async Task Logout_WhenRevocationAnswersServerError_StillSignsOut()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			RevocationStatus = HttpStatusCode.InternalServerError
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);
		AssertSessionCookieDeleted(response);
		stub.RevocationRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task Logout_WhenRevocationIsUnreachable_StillSignsOut()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			RevocationUnreachable = true
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);
		AssertSessionCookieDeleted(response);
		stub.RevocationRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task Logout_WhenRefreshIsUnavailable_ReturnsNoContent()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		stub.RefreshException = RefreshUnreachable();

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);
	}

	[Fact]
	public async Task Logout_WhenRefreshIsUnavailable_DeletesSessionCookie()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		stub.RefreshException = RefreshUnreachable();

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		AssertSessionCookieDeleted(response);
	}

	[Fact]
	public async Task Logout_WhenRefreshIsUnavailable_RevokesTheRefreshTokenTheCookieHolds()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		stub.RefreshException = RefreshUnreachable();

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		stub.RevocationRequests.Should().ContainSingle()
			.Which["token"].Should().Be(stub.RefreshToken);
	}

	[Fact]
	public async Task Logout_WithoutSession_ReturnsUnauthorizedSignInRequiredProblemWithoutDetail()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement.GetProperty("title").GetString().Should().Be("Sign-in is required.");
		body.RootElement.TryGetProperty(
			"detail",
			out _)
			.Should()
			.BeFalse();
	}

	[Fact]
	public async Task GetMe_WithTheSignInCookieAfterARefreshAndALogout_ReturnsUnauthorized()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		// The clock is never advanced, so the sign-in cookie arrives well inside the 30 seconds a refresh is reused for.
		var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(clock);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var refreshing = await browser.GetAsync(
			MePath,
			TestContext.Current.CancellationToken);

		using var logout = await browser.SendAsync(
			Logout(),
			TestContext.Current.CancellationToken);

		// Act
		using var response = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		using var scope = new AssertionScope();

		refreshing.StatusCode.Should().Be(HttpStatusCode.OK);
		logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
	}

	private static HttpRequestException RefreshUnreachable() =>
		new("The DM Auth stub's token endpoint is unreachable.");

	private static HttpRequestMessage Logout()
	{
		var request = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		request.Headers.Add(
			"X-CSRF",
			"1");

		return request;
	}

	private static void AssertSessionCookieDeleted(HttpResponseMessage response) =>
		SignInFlow.SetCookies(response).Should().Contain(cookie =>
			cookie.StartsWith(AuthenticationServiceCollectionExtensions.SessionCookieName + "=;")
			&& cookie.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT"));
}
