using System.Net;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Auth;

public class CurrentUserTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task GetMe_WithoutSession_ReturnsUnauthorizedProblemWithoutRedirect()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.GetAsync(
			"/api/auth/me",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		response.Headers.Location.Should().BeNull();
	}

	[Fact]
	public async Task GetMe_WithSession_ReturnsSubNameAndEmailFromIdToken()
	{
		// Arrange
		var stub = new DmAuthStub();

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
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement
			.EnumerateObject()
			.Select(property =>
				property.Name)
			.Should()
			.BeEquivalentTo(["sub", "name", "email"]);

		body.RootElement.GetProperty("sub").GetString().Should().Be(stub.Subject);
		body.RootElement.GetProperty("name").GetString().Should().Be(stub.Name);
		body.RootElement.GetProperty("email").GetString().Should().Be(stub.Email);
	}
}
