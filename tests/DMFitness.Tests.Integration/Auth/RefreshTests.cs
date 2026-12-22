using System.Globalization;
using System.Net;
using AwesomeAssertions.Execution;
using DMFitness.Tests.Integration.Common;
using Microsoft.Extensions.Time.Testing;

namespace DMFitness.Tests.Integration.Auth;

// The stub's expires_in is negative, so the access token is already expired when it is saved: no sleep and no wall-clock dependence.
public class RefreshTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string MePath = "/api/auth/me";

	private const int AlreadyExpired = -60;

	// Sign-in cookies and ID tokens are also checked against the real clock, so the fake one starts at the real current time.
	private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow);

	[Fact]
	public async Task GetMe_WithExpiredAccessToken_RefreshesWithClientSecretPostAndSavesRotatedTokens()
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

		// Act
		using var response = await browser.GetAsync(
			"/api/auth/me",
			TestContext.Current.CancellationToken);

		using var logout = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		logout.Headers.Add(
			"X-Requested-With",
			"XMLHttpRequest");

		using var logoutResponse = await browser.SendAsync(
			logout,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var refresh = stub.TokenRequests
			.Where(form =>
				form["grant_type"] == "refresh_token")
			.Should()
			.ContainSingle()
			.Subject;

		refresh["client_id"].Should().Be(DmAuthStub.ClientId);
		refresh["client_secret"].Should().Be(DmAuthStub.ClientSecret);
		refresh["refresh_token"].Should().Be(stub.RefreshToken);

		logoutResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
		stub.RevocationRequests.Should().ContainSingle()
			.Which["token"].Should().Be(stub.RotatedRefreshToken);
	}

	[Fact]
	public async Task GetMe_WhenRefreshIsRefused_ReturnsUnauthorized()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefusesRefresh = true
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.GetAsync(
			"/api/auth/me",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		stub.TokenRequests.Should().Contain(form =>
			form["grant_type"] == "refresh_token");
	}

	[Fact]
	public async Task GetMe_WithTwoConcurrentRequestsOnTheSameExpiredSession_RefreshesOnce()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		stub.HoldRefreshes();

		// Act
		var firstRequest = SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		await Task.WhenAny(
			firstRequest,
			stub.RefreshReceived);

		var secondRequest = SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		stub.ReleaseRefreshes();

		using var first = await firstRequest;
		using var second = await secondRequest;

		// Assert
		using var scope = new AssertionScope();

		first.StatusCode.Should().Be(HttpStatusCode.OK);
		second.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task GetMe_WithOldCookie29SecondsAfterRefresh_ReusesTheRotatedTokens()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var refreshing = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		_clock.Advance(TimeSpan.FromSeconds(29));

		// Act
		using var late = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		using var scope = new AssertionScope();

		refreshing.StatusCode.Should().Be(HttpStatusCode.OK);
		late.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().ContainSingle();

		var tokens = SessionCookie.ReadTokens(
			host,
			late);

		tokens["access_token"].Should().Be(stub.RotatedAccessToken);
		tokens["refresh_token"].Should().Be(stub.RotatedRefreshToken);
	}

	[Fact]
	public async Task GetMe_WithOldCookie29SecondsAfterRefresh_SavesAnExpiryWithin30SecondsAfterThatOfTheRefresh()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var refreshing = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		_clock.Advance(TimeSpan.FromSeconds(29));

		// Act
		using var late = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		var refreshedTokens = SessionCookie.ReadTokens(
			host,
			refreshing);

		var lateTokens = SessionCookie.ReadTokens(
			host,
			late);

		var refreshedExpiresAt = DateTimeOffset.Parse(
			refreshedTokens["expires_at"],
			CultureInfo.InvariantCulture);

		var lateExpiresAt = DateTimeOffset.Parse(
			lateTokens["expires_at"],
			CultureInfo.InvariantCulture);

		// The reused refresh's expires_in counts from the late request, which comes within the 30 seconds a refresh is reused for.
		lateExpiresAt
			.Should()
			.BeOnOrAfter(refreshedExpiresAt)
			.And
			.BeOnOrBefore(refreshedExpiresAt.AddSeconds(30));
	}

	[Fact]
	public async Task GetMe_WhenTheRequestThatStartedTheRefreshIsAborted_StillRefreshesForAnotherRequest()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired
		};

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var abort = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

		stub.HoldRefreshes();

		var starter = SignInFlow.GetWithCookiesAsync(
			client,
			MePath,
			SignInFlow.CookieHeader(round.Callback),
			abort.Token);

		await Task.WhenAny(
			starter,
			stub.RefreshReceived);

		// Act
		await abort.CancelAsync();

		var awaitStarter = async () =>
			await starter;

		await awaitStarter.Should().ThrowAsync<OperationCanceledException>();

		var otherRequest = SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		stub.ReleaseRefreshes();

		using var other = await otherRequest;

		// Assert
		using var scope = new AssertionScope();

		other.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task GetMe_AfterARefusedRefresh_RefreshesAgainWithTheSameCookie()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefusesRefresh = true
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var refused = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		stub.RefusesRefresh = false;

		// Act
		using var retried = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		using var scope = new AssertionScope();

		refused.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		retried.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().HaveCount(2);
	}

	[Fact]
	public async Task GetMe_AfterARefreshThatThrew_RefreshesAgainWithTheSameCookie()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshException = new IOException("The DM Auth stub broke the connection.")
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var failed = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		stub.RefreshException = null;

		// Act
		using var retried = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		using var scope = new AssertionScope();

		failed.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
		retried.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().HaveCount(2);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("not a date")]
	public async Task GetMe_WithoutReadableExpiresAt_RefreshesOnce(string? expiresAt)
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();
		using var client = host.CreateCookielessClient();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		var cookie = SessionCookie.WithExpiresAt(
			host,
			round.Callback,
			expiresAt);

		// Act
		using var response = await SignInFlow.GetWithCookiesAsync(
			client,
			MePath,
			cookie,
			TestContext.Current.CancellationToken);

		// Assert
		using var scope = new AssertionScope();

		response.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task GetMe_AfterARefreshWithoutExpiresIn_RefreshesAgainFiveMinutesLater()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshExpiresIn = null
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var refreshing = await browser.GetAsync(
			MePath,
			TestContext.Current.CancellationToken);

		var tokens = SessionCookie.ReadTokens(
			host,
			refreshing);

		var expectedExpiresAt = FiveMinutesFromNow();

		_clock.Advance(TimeSpan.FromSeconds(299));

		using var before = await browser.GetAsync(
			MePath,
			TestContext.Current.CancellationToken);

		var refreshesBefore = stub.RefreshRequests.Count;

		_clock.Advance(TimeSpan.FromSeconds(1));

		using var after = await browser.GetAsync(
			MePath,
			TestContext.Current.CancellationToken);

		// Assert
		using var scope = new AssertionScope();

		tokens.GetValueOrDefault("expires_at").Should().Be(expectedExpiresAt);
		before.StatusCode.Should().Be(HttpStatusCode.OK);
		refreshesBefore.Should().Be(1);
		after.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().HaveCount(2);
	}

	[Fact]
	public async Task GetMe_AfterARefreshWithUnreadableExpiresIn_SavesAnExpiryFiveMinutesLater()
	{
		// Arrange
		var stub = new DmAuthStub
		{
			ExpiresIn = AlreadyExpired,
			RefreshExpiresIn = "an hour"
		};

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(_clock);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Act
		using var response = await browser.GetAsync(
			MePath,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		SessionCookie
			.ReadTokens(
				host,
				response)
			.GetValueOrDefault("expires_at")
			.Should()
			.Be(FiveMinutesFromNow());
	}

	private string FiveMinutesFromNow() =>
		_clock
			.GetUtcNow()
			.AddMinutes(5)
			.ToString(
				"o",
				CultureInfo.InvariantCulture);
}
