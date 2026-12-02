using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;

namespace DMFitness.Tests.Integration.Auth;

public class CallbackTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Callback_WithReturnUrlOnClientOrigin_RedirectsToReturnUrlWithSessionCookie()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub,
			"http://localhost:5173/account");

		// Assert
		round.Callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		round.Callback.Headers.Location!.OriginalString.Should().Be("http://localhost:5173/account");

		SignInFlow.SetCookies(round.Callback).Should().Contain(cookie =>
			cookie.StartsWith(AuthenticationServiceCollectionExtensions.SessionCookieName + "="));
	}

	[Theory]
	[InlineData("http://evil.example/account")]
	[InlineData("//evil.example/account")]
	[InlineData("/account")]
	[InlineData("javascript:alert(1)")]
	public async Task Callback_WithReturnUrlOffClientOrigin_RedirectsToFirstClientOriginRoot(string returnUrl)
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub,
			returnUrl);

		// Assert
		round.Callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		round.Callback.Headers.Location!.OriginalString.Should().Be("http://localhost:5173/");
	}
}
