using System.Net;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Auth;

public class CsrfTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Theory]
	[InlineData("POST")]
	[InlineData("PUT")]
	[InlineData("PATCH")]
	[InlineData("DELETE")]
	public async Task Logout_WithSessionWithoutCsrfHeader_ReturnsBadRequestProblem(string method)
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var request = new HttpRequestMessage(
			new HttpMethod(method),
			"/api/auth/logout");

		// Act
		using var response = await browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

		if (method == "POST")
		{
			stub.RevocationRequests.Should().BeEmpty();
		}
	}

	[Fact]
	public async Task Logout_WithSessionAndLowercaseRequestedWithValue_ReturnsBadRequestProblem()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		request.Headers.Add(
			"X-Requested-With",
			"xmlhttprequest");

		// Act
		using var response = await browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		stub.RevocationRequests.Should().BeEmpty();
	}

	[Fact]
	public async Task Logout_WithSessionAndTwoRequestedWithValues_ReturnsBadRequestProblem()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		request.Headers.Add(
			"X-Requested-With",
			[
				"XMLHttpRequest",
				"XMLHttpRequest"
			]);

		// Act
		using var response = await browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		stub.RevocationRequests.Should().BeEmpty();
	}

	[Fact]
	public async Task Logout_WithSessionAndOnlyTheRetiredCsrfHeader_ReturnsBadRequestProblem()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			"/api/auth/logout");

		request.Headers.Add(
			"X-CSRF",
			"1");

		// Act
		using var response = await browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		stub.RevocationRequests.Should().BeEmpty();
	}
}
