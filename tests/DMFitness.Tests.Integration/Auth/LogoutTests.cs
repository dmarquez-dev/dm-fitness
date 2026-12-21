using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;

namespace DMFitness.Tests.Integration.Auth;

public class LogoutTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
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
