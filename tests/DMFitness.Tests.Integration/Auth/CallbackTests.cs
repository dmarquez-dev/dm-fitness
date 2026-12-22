using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace DMFitness.Tests.Integration.Auth;

public class CallbackTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string InvalidStateQuery = "?code=integration-test-code&state=not-a-valid-state";

	private const string TraceIdentifier = "failed-sign-in-trace-5c21";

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
	[InlineData("javascript:alert(1)")]
	public async Task Callback_WithReturnUrlOffClientOrigin_RedirectsToApiRoot(string returnUrl)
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
		round.Callback.Headers.Location!.OriginalString.Should().Be("/");
	}

	[Fact]
	public async Task Callback_WithLocalReturnUrl_RedirectsToThatPathOnTheApi()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub,
			"/account");

		// Assert
		round.Callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		round.Callback.Headers.Location!.OriginalString.Should().Be("/account");
	}

	[Fact]
	public async Task Callback_WithAccessDenied_RedirectsToFirstClientOriginRoot()
	{
		// Arrange
		await using var host = factory.WithDmAuthStub(new DmAuthStub());

		using var browser = host.CreateBrowser();

		using var challenge = await browser.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		// Act
		using var callback = await browser.GetAsync(
			SignInFlow.CallbackPath + AccessDeniedQuery(challenge),
			TestContext.Current.CancellationToken);

		// Assert
		callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		callback.Headers.Location!.OriginalString.Should().Be("http://localhost:5173/");
	}

	[Fact]
	public async Task Callback_WithInvalidState_RedirectsToFirstClientOriginRoot()
	{
		// Arrange
		await using var host = factory.WithDmAuthStub(new DmAuthStub());

		using var browser = host.CreateBrowser();

		// Act
		using var callback = await browser.GetAsync(
			SignInFlow.CallbackPath + InvalidStateQuery,
			TestContext.Current.CancellationToken);

		// Assert
		callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
		callback.Headers.Location!.OriginalString.Should().Be("http://localhost:5173/");
	}

	[Fact]
	public async Task Callback_WithAccessDenied_LogsOneWarningWithTheFailureType()
	{
		// Arrange
		var recorder = new LogRecorder();

		await using var host = factory
			.WithDmAuthStub(new DmAuthStub())
			.WithLogRecorder(recorder);

		using var client = host.CreateCookielessClient();

		using var challenge = await client.GetAsync(
			"/api/auth/login",
			TestContext.Current.CancellationToken);

		// Act
		await SendCallbackAsync(
			host,
			AccessDeniedQuery(challenge),
			SignInFlow.CookieHeader(challenge));

		// Assert
		AssertOneFailedSignInWarning(recorder);
	}

	[Fact]
	public async Task Callback_WithInvalidState_LogsOneWarningWithTheFailureType()
	{
		// Arrange
		var recorder = new LogRecorder();

		await using var host = factory
			.WithDmAuthStub(new DmAuthStub())
			.WithLogRecorder(recorder);

		// Act
		await SendCallbackAsync(
			host,
			InvalidStateQuery,
			string.Empty);

		// Assert
		AssertOneFailedSignInWarning(recorder);
	}

	private static string AccessDeniedQuery(HttpResponseMessage challenge) =>
		"?error=access_denied&state="
			+ Uri.EscapeDataString(SignInFlow.AuthorizationQuery(challenge)["state"].ToString());

	// Sent through the test server rather than a client, so that the test chooses the request's trace identifier.
	private static Task SendCallbackAsync(
		WebApplicationFactory<Program> host,
		string query,
		string cookieHeader) =>
			host.Server.SendAsync(
				context =>
				{
					context.TraceIdentifier = TraceIdentifier;
					context.Request.Method = HttpMethods.Get;
					context.Request.Path = SignInFlow.CallbackPath;
					context.Request.QueryString = new QueryString(query);
					context.Request.Headers.Cookie = cookieHeader;
				},
				TestContext.Current.CancellationToken);

	private static void AssertOneFailedSignInWarning(LogRecorder recorder)
	{
		var warning = recorder.Entries
			.Where(entry =>
				entry.Level >= LogLevel.Warning
				&& entry.Category == "DMAuth.AspNetCore.Internal.DmAuthSignInFailureRedirect")
			.Should()
			.ContainSingle()
			.Subject;

		warning.Level.Should().Be(LogLevel.Warning);
		warning.Values.GetValueOrDefault("ExceptionType").Should().NotBeNullOrEmpty();
	}
}
