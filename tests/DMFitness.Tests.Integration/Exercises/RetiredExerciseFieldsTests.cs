using System.Net;
using System.Text.Json.Nodes;
using DMFitness.Tests.Integration.Common.SqlServer;
using DMFitness.Tests.Integration.Persistence;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers that the retired exercise attributes level, category, force, mechanic and equipment are ignored wherever a client may still send them: as body members of POST and PUT, and as query parameters of the list.
///		They are not bound, not validated and never answer 400, and no response carries them.
///		The class has its own database; every test signs in as a subject no other test here uses, and the list tests read only catalog rows from the seed.
/// </summary>
public class RetiredExerciseFieldsTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	private const int CatalogSize = 876;

	// The 53 records of the seed file whose primary muscles hold biceps, counted on exercises.json by a JSON parse and by a raw-text regex.
	private const int CatalogBicepsCount = 53;

	[Fact]
	public async Task CreateExercise_WithRetiredMembersOutsideTheirOldVocabularies_ReturnsCreatedAndIgnoresThem()
	{
		// Arrange
		await using var user = await SignInAsync("retired-post-owner");

		var body = WithRetiredMembers(
			new JsonObject
			{
				["name"] = "Retired Members Press"
			});

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		var created = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);
		created["name"]!.GetValue<string>().Should().Be("Retired Members Press");
		AssertExactlyTheExerciseMembers(created);

		var fetched = await user.GetExerciseNodeAsync(created["id"]!.GetValue<Guid>());

		AssertExactlyTheExerciseMembers(fetched);
	}

	[Fact]
	public async Task UpdateExercise_WithRetiredMembersOutsideTheirOldVocabularies_ReturnsOkAndIgnoresThem()
	{
		// Arrange
		await using var user = await SignInAsync("retired-put-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Retired Members Row"));

		var body = WithRetiredMembers(ExerciseRequestBody.Replacement("Retired Members Row Renamed"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			body);

		var updated = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		updated["name"]!.GetValue<string>().Should().Be("Retired Members Row Renamed");
		AssertExactlyTheExerciseMembers(updated);
	}

	[Fact]
	public async Task ListExercises_WithRetiredParametersBesideMuscle_FiltersOnTheMuscleAlone()
	{
		// Arrange
		await using var user = await SignInAsync("retired-list-muscle");

		var expectedCount = ExerciseSeedFile.Records.Count(record =>
			record.PrimaryMuscles.Contains("biceps"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Get,
			"/api/exercises?source=catalog&muscle=biceps&equipment=barbell&level=expert&category=cardio");

		var page = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		expectedCount.Should().Be(CatalogBicepsCount);
		page["totalCount"]!.GetValue<int>().Should().Be(CatalogBicepsCount);
	}

	[Theory]
	[InlineData("equipment=dumbbell")]
	[InlineData("level=expert")]
	[InlineData("category=cardio")]
	[InlineData("force=pull")]
	[InlineData("mechanic=isolation")]
	public async Task ListExercises_WithOnlyARetiredParameter_ReturnsTheWholeCatalog(string retiredParameter)
	{
		// Arrange
		await using var user = await SignInAsync($"retired-list-{retiredParameter.Split('=')[0]}");

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Get,
			$"/api/exercises?source=catalog&{retiredParameter}");

		var page = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		page["totalCount"]!.GetValue<int>().Should().Be(CatalogSize);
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
	///		Adds the five retired members to a body, each with a value outside the vocabulary the attribute once had.
	/// </summary>
	/// <param name="body">
	///		The body to add them to.
	/// </param>
	/// <returns>
	///		The same body.
	/// </returns>
	private static JsonObject WithRetiredMembers(JsonObject body)
	{
		body["level"] = "not-a-level";
		body["category"] = "not-a-category";
		body["force"] = "not-a-force";
		body["mechanic"] = "not-a-mechanic";
		body["equipment"] = "not-equipment";

		return body;
	}

	/// <summary>
	///		Asserts that an exercise body has exactly the six members of an exercise, and so none of the retired ones.
	/// </summary>
	/// <param name="exercise">
	///		The exercise body.
	/// </param>
	private static void AssertExactlyTheExerciseMembers(JsonNode exercise) =>
		exercise
			.AsObject()
			.Select(member =>
				member.Key)
			.Should()
			.BeEquivalentTo(
			[
				"id",
				"name",
				"primaryMuscles",
				"secondaryMuscles",
				"instructions",
				"isCustom"
			]);
}
