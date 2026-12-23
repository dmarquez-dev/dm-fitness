using System.Net;
using System.Text.Json.Nodes;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers the field rules of POST /api/exercises and PUT /api/exercises/{id} against a real SQL Server database: each broken rule answers 400 ValidationProblem under its field's key, and nothing is written.
///		The class has its own database; every test signs in as a subject no other test here uses.
/// </summary>
public class CustomExerciseValidationTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	[Theory]
	[MemberData(
		nameof(ExerciseRequestBody.BrokenRules),
		MemberType = typeof(ExerciseRequestBody))]
	public async Task CreateExercise_WithBodyBreakingOneRule_ReturnsValidationProblemForThatFieldAndWritesNothing(
		string key,
		string variant)
	{
		// Arrange
		await using var user = await SignInAsync($"post-invalid-{key}-{variant}");

		var countBefore = await user.CountOwnAsync();

		var body = ExerciseRequestBody.Breaking(
			"Rule Breaker Press",
			key,
			variant);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.ErrorKeys(responseBody).Should().Equal(key);

		(await user.CountOwnAsync()).Should().Be(countBefore);
	}

	[Fact]
	public async Task CreateExercise_WithBodyBreakingEveryField_ReturnsValidationProblemNamingExactlyTheFourFieldsAndWritesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("post-invalid-every-field");

		var countBefore = await user.CountOwnAsync();

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.BreakingEveryField());

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.ErrorKeys(responseBody).Should().BeEquivalentTo(
		[
			"name",
			"primaryMuscles",
			"secondaryMuscles",
			"instructions"
		]);

		(await user.CountOwnAsync()).Should().Be(countBefore);
	}

	[Fact]
	public async Task CreateExercise_WithEveryLengthAndCountAtItsLimit_ReturnsCreated()
	{
		// Arrange
		await using var user = await SignInAsync("post-at-limits");

		var body = ExerciseRequestBody.Valid(
			" " + new string(
				'n',
				100) + " ");

		body["instructions"] = new JsonArray(
		[
			.. Enumerable
				.Range(
					1,
					30)
				.Select(number =>
					(JsonNode?)JsonValue.Create(
						number == 30
							? new string(
								's',
								1000)
							: $"Step {number}."))
		]);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);
	}

	[Theory]
	[MemberData(
		nameof(ExerciseRequestBody.BrokenRules),
		MemberType = typeof(ExerciseRequestBody))]
	public async Task UpdateExercise_WithBodyBreakingOneRule_ReturnsValidationProblemForThatFieldAndChangesNothing(
		string key,
		string variant)
	{
		// Arrange
		await using var user = await SignInAsync($"put-invalid-{key}-{variant}");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Steadfast Row"));

		var before = await user.GetExerciseNodeAsync(exercise.Id);

		var body = ExerciseRequestBody.Breaking(
			"Steadfast Row Changed",
			key,
			variant);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			body);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.ErrorKeys(responseBody).Should().Equal(key);

		var after = await user.GetExerciseNodeAsync(exercise.Id);

		JsonNode.DeepEquals(
			before,
			after)
			.Should()
			.BeTrue($"the exercise {before.ToJsonString()} should be unchanged, not {after.ToJsonString()}");
	}

	[Fact]
	public async Task UpdateExercise_WithBodyBreakingEveryField_ReturnsValidationProblemNamingExactlyTheFourFieldsAndChangesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("put-invalid-every-field");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Unbroken Row"));

		var before = await user.GetExerciseNodeAsync(exercise.Id);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			ExerciseRequestBody.BreakingEveryField());

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.ErrorKeys(responseBody).Should().BeEquivalentTo(ExerciseRequestBody.FieldKeys);

		var after = await user.GetExerciseNodeAsync(exercise.Id);

		JsonNode.DeepEquals(
			before,
			after)
			.Should()
			.BeTrue($"the exercise {before.ToJsonString()} should be unchanged, not {after.ToJsonString()}");
	}

	/// <summary>
	///		Signs in as <paramref name="subject"/> on a host derived from the class's factory.
	/// </summary>
	/// <param name="subject">
	///		The DM Auth "sub" of the user.
	/// </param>
	/// <returns>
	///		The session, which the caller disposes.
	/// </returns>
	private Task<ExerciseApiSession> SignInAsync(string subject) =>
		ExerciseApiSession.SignInAsync(
			fixture.Factory,
			subject);
}
