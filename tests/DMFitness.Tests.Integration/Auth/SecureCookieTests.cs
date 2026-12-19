using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;
using Microsoft.Extensions.Hosting;

namespace DMFitness.Tests.Integration.Auth;

/// <summary>
///		Covers the Secure attribute of the three sign-in cookies on plain http requests, where it depends on the environment.
/// </summary>
public class SecureCookieTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string CorrelationCookiePrefix = ".AspNetCore.Correlation.";

	private const string NonceCookiePrefix = ".AspNetCore.OpenIdConnect.Nonce.";

	[Theory]
	[InlineData(CorrelationCookiePrefix)]
	[InlineData(NonceCookiePrefix)]
	public async Task Login_OverHttpInProduction_SetsSecureCookie(string cookiePrefix)
	{
		// Arrange
		await using var host = factory.InEnvironment(Environments.Production);

		using var client = host.CreateCookielessClient();

		// Act
		using var response = await client.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		// Assert
		CookieAttributes(
			response,
			cookiePrefix)
			.Should()
			.Contain("secure");
	}

	[Theory]
	[InlineData(CorrelationCookiePrefix)]
	[InlineData(NonceCookiePrefix)]
	public async Task Login_OverHttpInDevelopment_SetsCookieWithoutSecure(string cookiePrefix)
	{
		// Arrange
		await using var host = factory.InEnvironment(Environments.Development);

		using var client = host.CreateCookielessClient();

		// Act
		using var response = await client.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		// Assert
		CookieAttributes(
			response,
			cookiePrefix)
			.Should()
			.NotContain("secure");
	}

	[Fact]
	public async Task Callback_OverHttpInProduction_SetsSecureSessionCookie()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory
			.WithDmAuthStub(stub)
			.InEnvironment(Environments.Production);

		using var client = host.CreateCookielessClient();

		using var challenge = await client.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		var query = SignInFlow.AuthorizationQuery(challenge);

		stub.Nonce = query["nonce"];

		// Act
		using var callback = await SignInFlow.GetWithCookiesOfAsync(
			client,
			SignInFlow.CallbackPath + "?code=integration-test-code&state=" + Uri.EscapeDataString(query["state"].ToString()),
			challenge);

		// Assert
		callback.RequestMessage!.RequestUri!.Scheme.Should().Be(Uri.UriSchemeHttp);
		callback.StatusCode.Should().Be(HttpStatusCode.Redirect);

		CookieAttributes(
			callback,
			AuthenticationServiceCollectionExtensions.SessionCookieName + "=")
			.Should()
			.Contain("secure");
	}

	private static IReadOnlyList<string> CookieAttributes(
		HttpResponseMessage response,
		string cookiePrefix)
	{
		var cookie = SignInFlow.SetCookies(response).Should().ContainSingle(setCookie =>
			setCookie.StartsWith(cookiePrefix))
			.Subject;

		return SignInFlow.CookieAttributes(cookie);
	}
}
