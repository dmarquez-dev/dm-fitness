using Microsoft.AspNetCore.Hosting;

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

	[Theory]
	[InlineData("GET")]
	[InlineData("POST")]
	[InlineData("PUT")]
	[InlineData("PATCH")]
	[InlineData("DELETE")]
	public async Task Preflight_FromAllowedOriginWithCsrfHeader_AllowsCredentialsMethodAndHeaders(string method)
	{
		// Arrange
		using var client = factory.CreateClient();

		using var request = CredentialedPreflight(
			"http://localhost:5173",
			method);

		// Act
		using var response = await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.Headers.GetValues(AllowOriginHeader).Should().Equal("http://localhost:5173");
		response.Headers.GetValues("Access-Control-Allow-Credentials").Should().Equal("true");

		HeaderList(
			response,
			"Access-Control-Allow-Methods")
			.Should()
			.Contain(method);

		HeaderList(
			response,
			"Access-Control-Allow-Headers")
			.Should()
			.Contain(["X-REQUESTED-WITH", "CONTENT-TYPE"]);
	}

	[Fact]
	public async Task Preflight_FromUnlistedOriginForPost_ReturnsNoAccessControlAllowHeader()
	{
		// Arrange
		using var client = factory.CreateClient();

		using var request = CredentialedPreflight(
			"http://localhost:5174",
			"POST");

		// Act
		using var response = await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);

		// Assert
		response.Headers
			.Concat(response.Content.Headers)
			.Select(header =>
				header.Key)
			.Should()
			.NotContain(name =>
				name.StartsWith(
					"Access-Control-Allow-",
					StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public async Task Start_WithWildcardOrigin_ThrowsInvalidOperationExceptionNamingKey()
	{
		// Arrange
		await using var host = factory.WithWebHostBuilder(builder =>
			builder.UseSetting(
				"Cors:AllowedOrigins:0",
				"*"));

		// Act
		var act = () =>
			host.CreateClient();

		// Assert
		act.Should()
			.Throw<InvalidOperationException>()
			.WithMessage("*Cors:AllowedOrigins*");
	}

	private static HttpRequestMessage CredentialedPreflight(
		string origin,
		string method)
	{
		var request = new HttpRequestMessage(
			HttpMethod.Options,
			"/api/auth/logout");

		request.Headers.Add(
			"Origin",
			origin);
		request.Headers.Add(
			"Access-Control-Request-Method",
			method);
		request.Headers.Add(
			"Access-Control-Request-Headers",
			"content-type,x-requested-with");

		return request;
	}

	private static IReadOnlyList<string> HeaderList(
		HttpResponseMessage response,
		string name) =>
			[
				.. response.Headers
					.GetValues(name)
					.SelectMany(value =>
						value.Split(','))
					.Select(value =>
						value
							.Trim()
							.ToUpperInvariant())
			];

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
