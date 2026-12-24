using System.Net;
using System.Text.Json;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		Covers how the OpenAPI document describes GET and PUT /api/settings: operation ids, tags, summaries, response codes and the weightUnit property of the bodies.
///		The class has its own database, and no test here signs in.
/// </summary>
public class SettingsOpenApiTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	[Theory]
	[InlineData(
		"get",
		"getSettings",
		new[] { "200", "401" })]
	[InlineData(
		"put",
		"updateSettings",
		new[] { "200", "400", "401" })]
	public async Task GetOpenApiDocument_InDevelopment_DescribesSettingsOperationWithItsIdTagSummaryAndExactResponses(
		string method,
		string operationId,
		string[] statusCodes)
	{
		// Arrange
		using var client = fixture.Factory.CreateClient();

		// Act
		using var document = await ReadDocumentAsync(client);

		// Assert
		var operation = document.RootElement
			.GetProperty("paths")
			.GetProperty(SettingsApiSession.Path)
			.GetProperty(method);

		operation.GetProperty("operationId").GetString().Should().Be(operationId);

		operation
			.GetProperty("tags")
			.EnumerateArray()
			.Select(tag =>
				tag.GetString())
			.Should()
			.Equal("Settings");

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

	[Theory]
	[InlineData(
		"put",
		"updateSettings",
		"requestBody")]
	[InlineData(
		"get",
		"getSettings",
		"200")]
	[InlineData(
		"put",
		"updateSettings",
		"200")]
	public async Task GetOpenApiDocument_InDevelopment_DeclaresWeightUnitInTheSettingsBodySchema(
		string method,
		string operationId,
		string part)
	{
		// Arrange
		using var client = fixture.Factory.CreateClient();

		// Act
		using var document = await ReadDocumentAsync(client);

		// Assert
		var operation = document.RootElement
			.GetProperty("paths")
			.GetProperty(SettingsApiSession.Path)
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
			document.RootElement,
			propertyNames,
			new HashSet<string>(StringComparer.Ordinal));

		propertyNames.Should().Contain("weightUnit");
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
	///		Resolves a local reference such as "#/components/schemas/UserSettingsDto" against the document.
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
