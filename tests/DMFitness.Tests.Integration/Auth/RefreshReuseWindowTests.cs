using System.Net;
using DMFitness.Tests.Integration.Common;
using Microsoft.Extensions.Time.Testing;

namespace DMFitness.Tests.Integration.Auth;

// The stub's expires_in is negative, so the access token is already expired when it is saved: no sleep and no wall-clock dependence.
public class RefreshReuseWindowTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string MePath = "/api/auth/me";

	private const int AlreadyExpired = -60;

	// Sign-in cookies and ID tokens are also checked against the real clock, so the fake one starts at the real current time.
	private readonly FakeTimeProvider _clock = new(DateTimeOffset.UtcNow);

	[Fact]
	public async Task GetMe_WithSignInCookie30SecondsAfterRefresh_StartsANewRefreshWithTheSignInRefreshToken()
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

		_clock.Advance(TimeSpan.FromSeconds(30));

		// Act
		using var late = await SignInFlow.GetWithCookiesOfAsync(
			client,
			MePath,
			round.Callback);

		// Assert
		refreshing.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.RefreshRequests.Should().HaveCount(2);
		stub.RefreshRequests[1]["refresh_token"].Should().Be(stub.RefreshToken);
	}
}
