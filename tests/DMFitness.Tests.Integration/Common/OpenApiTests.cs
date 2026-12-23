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

	[Fact]
	public async Task GetOpenApiDocument_InDevelopment_ListsExactlyTheFiveQueryParametersOfListExercises()
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var body = await ReadDocumentAsync(client);

		// Assert
		var operation = body.RootElement
			.GetProperty("paths")
			.GetProperty("/api/exercises")
			.GetProperty("get");

		operation.GetProperty("operationId").GetString().Should().Be("listExercises");

		operation
			.GetProperty("parameters")
			.EnumerateArray()
			.Where(parameter =>
				parameter.GetProperty("in").GetString() == "query")
			.Select(parameter =>
				parameter.GetProperty("name").GetString())
			.Should()
			.BeEquivalentTo(
			[
				"search",
				"muscle",
				"source",
				"page",
				"pageSize"
			]);
	}

	[Theory]
	[InlineData(
		"/api/exercises",
		"post",
		"createExercise",
		"requestBody",
		new[] { "name", "primaryMuscles", "secondaryMuscles", "instructions" })]
	[InlineData(
		"/api/exercises/{id}",
		"get",
		"getExercise",
		"200",
		new[] { "id", "name", "primaryMuscles", "secondaryMuscles", "instructions", "isCustom" })]
	[InlineData(
		"/api/exercises",
		"get",
		"listExercises",
		"200",
		new[] { "items", "page", "pageSize", "totalCount", "id", "name", "primaryMuscles", "isCustom" })]
	public async Task GetOpenApiDocument_InDevelopment_DeclaresNoRetiredExercisePropertyInAnySchemaReachableFromTheOperation(
		string path,
		string method,
		string operationId,
		string part,
		string[] expectedProperties)
	{
		// Arrange
		using var client = factory.CreateClient();

		// Act
		using var body = await ReadDocumentAsync(client);

		// Assert
		var operation = body.RootElement
			.GetProperty("paths")
			.GetProperty(path)
			.GetProperty(method);

		operation.GetProperty("operationId").GetString().Should().Be(operationId);

		var root = part == "requestBody"
			? operation.GetProperty("requestBody")
			: operation
				.GetProperty("responses")
				.GetProperty(part);

		var propertyNames = new HashSet<string>(StringComparer.Ordinal);

		CollectPropertyNames(
			root,
			body.RootElement,
			propertyNames,
			new HashSet<string>(StringComparer.Ordinal));

		// The expected properties show the walk reached the operation's schemas, so an empty walk cannot pass.
		propertyNames.Should().Contain(expectedProperties);
		propertyNames
			.Select(name =>
				name.ToLowerInvariant())
			.Should()
			.NotContain(
			[
				"level",
				"category",
				"force",
				"mechanic",
				"equipment"
			]);
	}

	/// <summary>
	///		Reads the OpenAPI document and requires 200.
	/// </summary>
	/// <param name="client">
	///		The client to read it with.
	/// </param>
	/// <returns>
	///		The document, which the caller disposes.
	/// </returns>
	private static async Task<JsonDocument> ReadDocumentAsync(HttpClient client)
	{
		using var response = await client.GetAsync(
			"/openapi/v1.json",
			TestContext.Current.CancellationToken);

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
	}

	/// <summary>
	///		Collects the name of every property declared anywhere beneath <paramref name="element"/>, following every "$ref" into the document once.
	///		Every nested object and array is walked, so properties under items, allOf, anyOf, oneOf, additionalProperties and content are found alike.
	/// </summary>
	/// <param name="element">
	///		The part of the document to walk.
	/// </param>
	/// <param name="document">
	///		The document's root, which local references resolve against.
	/// </param>
	/// <param name="propertyNames">
	///		The names collected so far.
	/// </param>
	/// <param name="visitedReferences">
	///		The references already followed, so a recursive schema is walked once.
	/// </param>
	private static void CollectPropertyNames(
		JsonElement element,
		JsonElement document,
		HashSet<string> propertyNames,
		HashSet<string> visitedReferences)
	{
		if (element.ValueKind == JsonValueKind.Array)
		{
			foreach (var item in element.EnumerateArray())
			{
				CollectPropertyNames(
					item,
					document,
					propertyNames,
					visitedReferences);
			}

			return;
		}

		if (element.ValueKind != JsonValueKind.Object)
		{
			return;
		}

		foreach (var member in element.EnumerateObject())
		{
			if (member.Name == "$ref"
				&& member.Value.ValueKind == JsonValueKind.String)
			{
				var reference = member.Value.GetString()!;

				if (visitedReferences.Add(reference))
				{
					CollectPropertyNames(
						Resolve(
							document,
							reference),
						document,
						propertyNames,
						visitedReferences);
				}

				continue;
			}

			if (member.Name == "properties"
				&& member.Value.ValueKind == JsonValueKind.Object)
			{
				foreach (var property in member.Value.EnumerateObject())
				{
					propertyNames.Add(property.Name);
				}
			}

			CollectPropertyNames(
				member.Value,
				document,
				propertyNames,
				visitedReferences);
		}
	}

	/// <summary>
	///		Resolves a local reference such as "#/components/schemas/ExerciseDto" against the document.
	/// </summary>
	/// <param name="document">
	///		The document's root.
	/// </param>
	/// <param name="reference">
	///		The reference.
	/// </param>
	/// <returns>
	///		The referenced element.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the reference is not local.
	/// </exception>
	private static JsonElement Resolve(
		JsonElement document,
		string reference)
	{
		if (!reference.StartsWith(
			"#/",
			StringComparison.Ordinal))
		{
			throw new InvalidOperationException($"The reference '{reference}' is not local to the document.");
		}

		var target = document;

		foreach (var segment in reference[2..].Split('/'))
		{
			target = target.GetProperty(segment
				.Replace(
					"~1",
					"/",
					StringComparison.Ordinal)
				.Replace(
					"~0",
					"~",
					StringComparison.Ordinal));
		}

		return target;
	}
}
