using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;

namespace DMFitness.Tests.Integration.Auth;

public class SessionCookieTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Callback_OverHttp_SetsHttpOnlyLaxSessionCookieWithoutSecure()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser("http://localhost");

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Assert
		var attributes = SignInFlow.CookieAttributes(SessionCookie(round.Callback));

		attributes.Should().Contain("httponly");
		attributes.Should().Contain("samesite=lax");
		attributes.Should().NotContain("secure");
	}

	[Fact]
	public async Task Callback_OverHttps_SetsSecureSessionCookie()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser("https://localhost");

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Assert
		round.Callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		SignInFlow.CookieAttributes(SessionCookie(round.Callback)).Should().Contain("secure");
	}

	[Fact]
	public async Task SignInAndGetMe_WithSentinelTokens_ExposeNoTokenToJavaScript()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var me = await browser.GetAsync(
			"/api/auth/me",
			TestContext.Current.CancellationToken);

		// Assert
		me.StatusCode.Should().Be(HttpStatusCode.OK);
		stub.IssuedIdToken.Should().NotBeNullOrEmpty();

		string[] tokens = [stub.AccessToken, stub.IssuedIdToken!, stub.RefreshToken];

		HttpResponseMessage[] responses = [round.Challenge, round.Callback, me];

		foreach (var response in responses)
		{
			var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

			foreach (var token in tokens)
			{
				body.Should().NotContain(token);
			}

			SignInFlow.SetCookies(response).Should().AllSatisfy(cookie =>
				SignInFlow.CookieAttributes(cookie).Should().Contain("httponly"));
		}
	}

	private static string SessionCookie(HttpResponseMessage response) =>
		SignInFlow.SetCookies(response).Should().ContainSingle(cookie =>
			cookie.StartsWith(AuthenticationServiceCollectionExtensions.SessionCookieName + "="))
			.Subject;
}
