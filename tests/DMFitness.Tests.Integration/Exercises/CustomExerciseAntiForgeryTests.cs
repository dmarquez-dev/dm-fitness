using System.Net;
using System.Text.Json.Nodes;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers the anti-forgery header on POST, PUT and DELETE of custom exercises against a real SQL Server database: signed in but without X-Requested-With, each answers 400 ProblemDetails and writes nothing.
///		The class has its own database; every test signs in as a subject no other test here uses.
/// </summary>
public class CustomExerciseAntiForgeryTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	[Fact]
	public async Task CreateExercise_WithSessionWithoutRequestedWith_ReturnsBadRequestProblemAndWritesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("csrf-post-owner");

		var countBefore = await user.CountOwnAsync();

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.Valid("Forged Press"),
			withRequestedWith: false);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		AssertAntiForgeryProblem(
			response,
			responseBody);

		(await user.CountOwnAsync()).Should().Be(countBefore);
	}

	[Fact]
	public async Task UpdateExercise_WithSessionWithoutRequestedWith_ReturnsBadRequestProblemAndChangesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("csrf-put-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Guarded Row"));

		var before = await user.GetExerciseNodeAsync(exercise.Id);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			ExerciseRequestBody.Replacement("Forged Row"),
			withRequestedWith: false);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		AssertAntiForgeryProblem(
			response,
			responseBody);

		var after = await user.GetExerciseNodeAsync(exercise.Id);

		JsonNode.DeepEquals(
			before,
			after)
			.Should()
			.BeTrue($"the exercise {before.ToJsonString()} should be unchanged, not {after.ToJsonString()}");
	}

	[Fact]
	public async Task DeleteExercise_WithSessionWithoutRequestedWith_ReturnsBadRequestProblemAndKeepsTheExercise()
	{
		// Arrange
		await using var user = await SignInAsync("csrf-delete-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Guarded Curl"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Delete,
			$"/api/exercises/{exercise.Id}",
			withRequestedWith: false);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		AssertAntiForgeryProblem(
			response,
			responseBody);

		var after = await user.GetExerciseAsync(exercise.Id);

		after.Id.Should().Be(exercise.Id);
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

	/// <summary>
	///		Asserts that a response is the plain 400 ProblemDetails of a missing anti-forgery header, not a ValidationProblem.
	/// </summary>
	/// <param name="response">
	///		The response.
	/// </param>
	/// <param name="responseBody">
	///		The response's body.
	/// </param>
	private static void AssertAntiForgeryProblem(
		HttpResponseMessage response,
		string responseBody)
	{
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.HasErrors(responseBody).Should().BeFalse();
	}
}
