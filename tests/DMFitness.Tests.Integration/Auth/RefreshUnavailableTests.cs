using System.Net;
using System.Text.Json;
using AwesomeAssertions.Execution;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;

namespace DMFitness.Tests.Integration.Auth;

// The stub's expires_in is negative, so the access token is already expired when it is saved and the next request refreshes it.
// The stub's refresh raising HttpRequestException stands in for DM Auth being unreachable.
public class RefreshUnavailableTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string MePath = "/api/auth/me";

	private const string LoginPath = "/api/auth/login";

	private const string RefreshUnavailableTitle = "The session could not be refreshed.";

	private const int AlreadyExpired = -60;

	[Fact]
	public async Task GetMe_WhenRefreshIsUnavailable_ReturnsServiceUnavailableProblem()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshException = Unreachable()
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		(await ProblemTitleAsync(response)).Should().Be(RefreshUnavailableTitle);
	}

	[Fact]
	public async Task GetMe_WhenRefreshIsUnavailable_KeepsTheSessionCookie()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshException = Unreachable()
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		using var scope = new AssertionScope();

		response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		SignInFlow.SetCookies(response).Should().NotContain(cookie =>
			cookie.StartsWith(AuthenticationServiceCollectionExtensions.SessionCookieName + "="));
	}

	[Fact]
	public async Task GetMe_AfterAnUnavailableRefresh_RefreshesAgainAndSavesTheRotatedTokens()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshException = Unreachable()
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var unavailable = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		stub.RefreshException = null;

		// Act
		using var recovered = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		unavailable.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		recovered.StatusCode.Should().Be(HttpStatusCode.OK);

		var tokens = SessionCookie.ReadTokens(
			host,
			recovered);

		tokens["access_token"].Should().Be(stub.RotatedAccessToken);
		tokens["refresh_token"].Should().Be(stub.RotatedRefreshToken);
	}

	[Fact]
	public async Task Login_WithSessionWhenRefreshIsUnavailable_ReturnsServiceUnavailableProblemWithoutRedirect()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshException = Unreachable()
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await SignInFlow.GetWithCookiesOfAsync(
			client,
			LoginPath,
			round.Callback);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		response.Headers.Location.Should().BeNull();
		(await ProblemTitleAsync(response)).Should().Be(RefreshUnavailableTitle);
	}

	private static HttpRequestException Unreachable() =>
		new("The DM Auth stub's token endpoint is unreachable.");

	private static async Task<string?> ProblemTitleAsync(HttpResponseMessage response)
	{
		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		return body.RootElement
			.GetProperty("title")
			.GetString();
	}
}
