using System.Net;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Auth;

// The stub's expires_in is negative, so the access token is already expired when it is saved: no sleep and no wall-clock dependence.
public class RefreshTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const int AlreadyExpired = -60;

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
			"X-CSRF",
			"1");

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
}
