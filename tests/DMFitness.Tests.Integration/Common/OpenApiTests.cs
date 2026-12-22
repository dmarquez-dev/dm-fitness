using System.Net;
using System.Text.Json;

namespace DMFitness.Tests.Integration.Common;

public class OpenApiTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task GetOpenApiDocument_InDevelopment_ReturnsDocumentWithHealthPaths()
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/openapi/v1.json",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		body.RootElement.TryGetProperty(
			"openapi",
			out _)
			.Should()
			.BeTrue();

		var paths = body.RootElement
			.GetProperty("paths")
			.EnumerateObject()
			.Select(path =>
				path.Name)
			.ToList();

		paths.Should().Contain("/health");
		paths.Should().Contain("/health/ready");
	}

	[Theory]
	[InlineData(
		"/api/auth/login",
		"get")]
	[InlineData(
		"/api/auth/logout",
		"post")]
	[InlineData(
		"/api/auth/me",
		"get")]
	public async Task GetOpenApiDocument_InDevelopment_TagsAuthOperationWithAuthOnly(
		string path,
		string method)
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var response = await client.GetAsync(
			"/openapi/v1.json",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		var tags = body.RootElement
			.GetProperty("paths")
			.GetProperty(path)
			.GetProperty(method)
			.GetProperty("tags")
			.EnumerateArray()
			.Select(tag =>
				tag.GetString())
			.ToList();

		tags.Should().Equal("Auth");
	}
}
