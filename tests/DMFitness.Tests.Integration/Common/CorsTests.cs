namespace DMFitness.Tests.Integration.Common;

public class CorsTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	private const string AllowOriginHeader = "Access-Control-Allow-Origin";

	[Fact]
	public async Task Preflight_FromAllowedOrigin_ReturnsThatOrigin()
	{
		// Arrange
		using var client = factory.CreateClient();

		using var request = Preflight("http://localhost:5173");

		// Act
		using var response = await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.Headers.TryGetValues(
			AllowOriginHeader,
			out var origins)
			.Should()
			.BeTrue();

		origins.Should().Equal("http://localhost:5173");
	}

	[Fact]
	public async Task Preflight_FromOtherOrigin_ReturnsNoAllowOriginHeader()
	{
		// Arrange
		using var client = factory.CreateClient();

		using var request = Preflight("http://localhost:5174");

		// Act
		using var response = await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.Headers.Contains(AllowOriginHeader).Should().BeFalse();
	}

	private static HttpRequestMessage Preflight(string origin)
	{
		var request = new HttpRequestMessage(
			HttpMethod.Options,
			"/health");

		request.Headers.Add(
			"Origin",
			origin);
		request.Headers.Add(
			"Access-Control-Request-Method",
			"GET");

		return request;
	}
}
