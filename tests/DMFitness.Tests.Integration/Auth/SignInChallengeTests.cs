using System.Net;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Auth;

public class SignInChallengeTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Login_WithoutSession_RedirectsToAuthorizationEndpointWithCodeFlowAndPkce()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.GetAsync(
			"/api/auth/login?returnUrl=" + Uri.EscapeDataString("http://localhost:5173/account"),
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Redirect);
		response.Headers.Location!.AbsoluteUri.Should().StartWith(DmAuthStub.AuthorizationEndpoint);

		var query = SignInFlow.AuthorizationQuery(response);

		query["response_type"].ToString().Should().Be("code");
		query["code_challenge_method"].ToString().Should().Be("S256");
		query["code_challenge"].ToString().Should().NotBeNullOrEmpty();
		query["scope"].ToString().Split(' ').Should().Contain(["openid", "profile", "email", "offline_access"]);
		query["redirect_uri"].ToString().Should().EndWith("/signin-oidc");
		query.GetValueOrDefault("response_mode").ToString().Should().NotBe("form_post");
	}

	[Fact]
	public async Task Login_WithoutSession_SetsHttpOnlyLaxCorrelationAndNonceCookies()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Redirect);

		var cookies = SignInFlow.SetCookies(response);

		cookies.Should().Contain(cookie =>
			cookie.StartsWith(".AspNetCore.Correlation."));
		cookies.Should().Contain(cookie =>
			cookie.StartsWith(".AspNetCore.OpenIdConnect.Nonce."));
		cookies.Should().AllSatisfy(cookie =>
		{
			var attributes = SignInFlow.CookieAttributes(cookie);

			attributes.Should().Contain("httponly");
			attributes.Should().Contain("samesite=lax");
		});
	}
}
