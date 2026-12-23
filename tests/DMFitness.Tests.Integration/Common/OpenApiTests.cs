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

	[Theory]
	[InlineData(
		"/api/exercises",
		"post",
		"createExercise",
		new[] { "201", "400", "401", "409" })]
	[InlineData(
		"/api/exercises/{id}",
		"put",
		"updateExercise",
		new[] { "200", "400", "401", "404", "409" })]
	[InlineData(
		"/api/exercises/{id}",
		"delete",
		"deleteExercise",
		new[] { "204", "400", "401", "404" })]
	public async Task GetOpenApiDocument_InDevelopment_DescribesCustomExerciseOperation(
		string path,
		string method,
		string operationId,
		string[] statusCodes)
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

		var operation = body.RootElement
			.GetProperty("paths")
			.GetProperty(path)
			.GetProperty(method);

		operation.GetProperty("operationId").GetString().Should().Be(operationId);

		operation
			.GetProperty("tags")
			.EnumerateArray()
			.Select(tag =>
				tag.GetString())
			.Should()
			.Equal("Exercises");

		operation.TryGetProperty(
			"summary",
			out var summary)
			.Should()
			.BeTrue();
		summary.GetString().Should().NotBeNullOrWhiteSpace();

		operation
			.GetProperty("responses")
			.EnumerateObject()
			.Select(status =>
				status.Name)
			.Should()
			.BeEquivalentTo(statusCodes);
	}
}
