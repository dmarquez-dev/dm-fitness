using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Reads the JSON bodies the exercise endpoints answer with.
/// </summary>
public static class ExerciseApiJson
{
	/// <summary>
	///		Options under which a missing, unexpected or wrongly-null property fails deserialization, so a field the API drops cannot pass as a null.
	/// </summary>
	public static readonly JsonSerializerOptions StrictOptions = new(JsonSerializerDefaults.Web)
	{
		RespectNullableAnnotations = true,
		RespectRequiredConstructorParameters = true,
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
	};

	/// <summary>
	///		Reads a response body as <typeparamref name="T"/> under <see cref="StrictOptions"/>.
	/// </summary>
	/// <typeparam name="T">
	///		The type of the body.
	/// </typeparam>
	/// <param name="response">
	///		The response to read.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the body is the JSON null.
	/// </exception>
	public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
		await response.Content.ReadFromJsonAsync<T>(
			StrictOptions,
			TestContext.Current.CancellationToken)
			?? throw new InvalidOperationException($"The response body is not a {typeof(T).Name}.");

	/// <summary>
	///		Reads a response body as a JSON node, so two bodies can be compared property by property.
	/// </summary>
	/// <param name="response">
	///		The response to read.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the body is the JSON null.
	/// </exception>
	public static async Task<JsonNode> ReadNodeAsync(HttpResponseMessage response) =>
		JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
			?? throw new InvalidOperationException("The response body is the JSON null.");

	/// <summary>
	///		Returns the keys of a ValidationProblem body's errors object, in body order.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The keys of errors.
	/// </returns>
	public static IReadOnlyList<string> ErrorKeys(string body)
	{
		using var document = JsonDocument.Parse(body);

		return
		[
			.. document.RootElement
				.GetProperty("errors")
				.EnumerateObject()
				.Select(property =>
					property.Name)
		];
	}

	/// <summary>
	///		Returns the detail of a ProblemDetails body, or null when it has none.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The detail.
	/// </returns>
	public static string? Detail(string body)
	{
		using var document = JsonDocument.Parse(body);

		return document.RootElement.TryGetProperty(
			"detail",
			out var detail)
			? detail.GetString()
			: null;
	}

	/// <summary>
	///		Returns whether a body has an errors property, which a ValidationProblem has and a plain ProblemDetails does not.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		True when the body has an errors property.
	/// </returns>
	public static bool HasErrors(string body)
	{
		using var document = JsonDocument.Parse(body);

		return document.RootElement.TryGetProperty(
			"errors",
			out _);
	}
}
