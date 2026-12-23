using System.Net;
using System.Text.Json.Nodes;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers creating, updating, deleting and reading custom exercises against a real SQL Server database migrated and seeded by the application.
///		The class has its own database; every test signs in as subjects no other test here uses, and reads only the custom exercises it created and catalog rows from the seed.
/// </summary>
public class CustomExerciseApiTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	private const string NotFoundDetail = "Exercise not found.";

	private const string ConflictDetail = "You already have a custom exercise with this name.";

	[Fact]
	public async Task CreateExercise_WithValidBody_ReturnsCreatedWithLocationAndTheExerciseAsGetReturnsIt()
	{
		// Arrange
		await using var user = await SignInAsync("create-valid-owner");

		var body = ExerciseRequestBody.Valid("  Cable Crossover Press  ");

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		var created = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);

		var id = created["id"]!.GetValue<Guid>();

		response.Headers.Location.Should().NotBeNull();
		response.Headers.Location!.OriginalString.Should().Be($"/api/exercises/{id}");

		created["isCustom"]!.GetValue<bool>().Should().BeTrue();
		created["name"]!.GetValue<string>().Should().Be("Cable Crossover Press");
		AssertFieldsEqual(
			created,
			body,
			"Cable Crossover Press");

		var fetched = await user.GetExerciseNodeAsync(id);

		JsonNode.DeepEquals(
			created,
			fetched)
			.Should()
			.BeTrue($"the 201 body {created.ToJsonString()} should equal the GET body {fetched.ToJsonString()}");
	}

	[Fact]
	public async Task UpdateExercise_OwnCustomExerciseWithNewValues_ReturnsOkWithEveryNewValueAndGetReturnsTheSameBody()
	{
		// Arrange
		await using var user = await SignInAsync("update-valid-owner");

		var original = await user.CreateAsync(ExerciseRequestBody.Valid("Original Fly"));

		var replacement = ExerciseRequestBody.Replacement(" Hammer Curl Variation ");

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{original.Id}",
			replacement);

		var updated = await ExerciseApiJson.ReadNodeAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		updated["id"]!.GetValue<Guid>().Should().Be(original.Id);
		updated["isCustom"]!.GetValue<bool>().Should().BeTrue();
		AssertFieldsEqual(
			updated,
			replacement,
			"Hammer Curl Variation");

		var fetched = await user.GetExerciseNodeAsync(original.Id);

		JsonNode.DeepEquals(
			updated,
			fetched)
			.Should()
			.BeTrue($"the 200 body {updated.ToJsonString()} should equal the GET body {fetched.ToJsonString()}");
	}

	[Fact]
	public async Task CreateExercise_WithBodyHoldingOnlyANameAndPrimaryMuscles_ReturnsCreatedWithTheOtherListsEmpty()
	{
		// Arrange
		await using var user = await SignInAsync("create-name-and-primary-owner");

		var body = new JsonObject
		{
			["name"] = "Name And Primary Curl",
			["primaryMuscles"] = new JsonArray("biceps")
		};

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);

		var created = await ExerciseApiJson.ReadAsync<ExerciseDto>(response);

		created.Name.Should().Be("Name And Primary Curl");
		created.PrimaryMuscles.Should().Equal("biceps");
		created.SecondaryMuscles.Should().BeEmpty();
		created.Instructions.Should().BeEmpty();
	}

	[Fact]
	public async Task UpdateExercise_OwnCustomExerciseWithBodyHoldingOnlyANewName_ReturnsOkAndClearsTheLists()
	{
		// Arrange
		await using var user = await SignInAsync("update-clears-owner");

		var original = await user.CreateAsync(ExerciseRequestBody.Valid("Clearable Press"));

		var body = new JsonObject
		{
			["name"] = "Cleared Press"
		};

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{original.Id}",
			body);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var fetched = await user.GetExerciseAsync(original.Id);

		fetched.Name.Should().Be("Cleared Press");
		fetched.PrimaryMuscles.Should().BeEmpty();
		fetched.SecondaryMuscles.Should().BeEmpty();
		fetched.Instructions.Should().BeEmpty();
	}

	[Fact]
	public async Task DeleteExercise_OwnCustomExercise_ReturnsNoContentAndGetReturnsNotFound()
	{
		// Arrange
		await using var user = await SignInAsync("delete-valid-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Doomed Raise"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Delete,
			$"/api/exercises/{exercise.Id}");

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NoContent);
		responseBody.Should().BeEmpty();

		using var lookup = await user.SendAsync(
			HttpMethod.Get,
			$"/api/exercises/{exercise.Id}");

		lookup.StatusCode.Should().Be(HttpStatusCode.NotFound);
		lookup.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
	}

	[Theory]
	[InlineData("catalog")]
	[InlineData("other-user")]
	[InlineData("unknown")]
	[InlineData("malformed")]
	public async Task UpdateExercise_OfTargetTheCallerDoesNotOwn_ReturnsNotFoundProblemAndChangesNothing(string target)
	{
		// Arrange
		await using var caller = await SignInAsync($"put-404-{target}-caller");
		await using var owner = await SignInAsync($"put-404-{target}-owner");

		var (path, targetId, targetReader) = await ArrangeTargetAsync(
			target,
			caller,
			owner);

		var before = targetId is null
			? null
			: await targetReader.GetExerciseNodeAsync(targetId.Value);

		// Act
		using var response = await caller.SendAsync(
			HttpMethod.Put,
			path,
			ExerciseRequestBody.Replacement("Hijacked Name"));

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(NotFoundDetail);

		if (targetId is not null)
		{
			var after = await targetReader.GetExerciseNodeAsync(targetId.Value);

			JsonNode.DeepEquals(
				before,
				after)
				.Should()
				.BeTrue($"the target {before!.ToJsonString()} should be unchanged, not {after.ToJsonString()}");
		}
	}

	[Theory]
	[InlineData("catalog")]
	[InlineData("other-user")]
	[InlineData("unknown")]
	[InlineData("malformed")]
	public async Task DeleteExercise_OfTargetTheCallerDoesNotOwn_ReturnsNotFoundProblemAndKeepsTheTarget(string target)
	{
		// Arrange
		await using var caller = await SignInAsync($"delete-404-{target}-caller");
		await using var owner = await SignInAsync($"delete-404-{target}-owner");

		var (path, targetId, targetReader) = await ArrangeTargetAsync(
			target,
			caller,
			owner);

		// Act
		using var response = await caller.SendAsync(
			HttpMethod.Delete,
			path);

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(NotFoundDetail);

		if (targetId is not null)
		{
			var after = await targetReader.GetExerciseAsync(targetId.Value);

			after.Id.Should().Be(targetId.Value);
		}
	}

	[Fact]
	public async Task GetExercise_OfAnotherUsersCustomExercise_ReturnsNotFoundProblemWhileTheOwnerGetsIt()
	{
		// Arrange
		await using var userA = await SignInAsync("get-other-a");
		await using var userB = await SignInAsync("get-other-b");

		var exercise = await userB.CreateAsync(ExerciseRequestBody.Valid("Private Row"));

		// Act
		using var response = await userA.SendAsync(
			HttpMethod.Get,
			$"/api/exercises/{exercise.Id}");

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(NotFoundDetail);

		var ownersView = await userB.GetExerciseAsync(exercise.Id);

		ownersView.Name.Should().Be("Private Row");
	}

	[Theory]
	[InlineData(
		"cable fly",
		"lower")]
	[InlineData(
		"  CABLE FLY  ",
		"padded-upper")]
	public async Task CreateExercise_WithNameTheCallerHasInAnotherCase_ReturnsConflictProblemAndWritesNothing(
		string name,
		string caseLabel)
	{
		// Arrange
		await using var user = await SignInAsync($"post-409-cable-{caseLabel}");

		await user.CreateAsync(ExerciseRequestBody.Valid("Cable Fly"));

		var countBefore = await user.CountOwnAsync();

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.Valid(name));

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Conflict);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(ConflictDetail);

		(await user.CountOwnAsync()).Should().Be(countBefore);
	}

	[Fact]
	public async Task CreateExercise_WithNonAsciiNameTheCallerHasInAnotherCase_ReturnsConflictProblemAndWritesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("post-409-elan");

		await user.CreateAsync(ExerciseRequestBody.Valid("Élan Squat"));

		var countBefore = await user.CountOwnAsync();

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.Valid("élan squat"));

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Conflict);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(ConflictDetail);

		(await user.CountOwnAsync()).Should().Be(countBefore);
	}

	[Fact]
	public async Task UpdateExercise_ToNameAnotherOfTheCallersExercisesHasInAnotherCase_ReturnsConflictProblemAndChangesNothing()
	{
		// Arrange
		await using var user = await SignInAsync("put-409-owner");

		await user.CreateAsync(ExerciseRequestBody.Valid("Cable Fly"));

		var other = await user.CreateAsync(ExerciseRequestBody.Valid("Pec Deck"));

		var before = await user.GetExerciseNodeAsync(other.Id);

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{other.Id}",
			ExerciseRequestBody.Replacement("CABLE FLY"));

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Conflict);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.Detail(responseBody).Should().Be(ConflictDetail);

		var after = await user.GetExerciseNodeAsync(other.Id);

		JsonNode.DeepEquals(
			before,
			after)
			.Should()
			.BeTrue($"the exercise {before.ToJsonString()} should be unchanged, not {after.ToJsonString()}");
	}

	[Fact]
	public async Task CreateExercise_WithTheNameOfACatalogExercise_ReturnsCreated()
	{
		// Arrange
		await using var user = await SignInAsync("post-catalog-name-owner");

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.Valid("Barbell Curl"));

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);
	}

	[Fact]
	public async Task CreateExercise_WithTheNameOfAnotherUsersCustomExercise_ReturnsCreated()
	{
		// Arrange
		await using var userA = await SignInAsync("post-shared-name-a");
		await using var userB = await SignInAsync("post-shared-name-b");

		await userB.CreateAsync(ExerciseRequestBody.Valid("Shared Name Lift"));

		// Act
		using var response = await userA.SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			ExerciseRequestBody.Valid("Shared Name Lift"));

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);
	}

	[Fact]
	public async Task UpdateExercise_KeepingItsOwnName_ReturnsOk()
	{
		// Arrange
		await using var user = await SignInAsync("put-keep-name-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Steady Name Press"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			ExerciseRequestBody.Replacement("Steady Name Press"));

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var fetched = await user.GetExerciseAsync(exercise.Id);

		fetched.Name.Should().Be("Steady Name Press");
		fetched.Instructions.Should().Equal(
			"Hold the dumbbells at your sides.",
			"Curl them up.",
			"Lower them slowly.");
	}

	[Fact]
	public async Task UpdateExercise_ChangingOnlyTheLetterCaseOfItsName_ReturnsOkAndStoresTheNewCase()
	{
		// Arrange
		await using var user = await SignInAsync("put-recase-owner");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("quiet name press"));

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Put,
			$"/api/exercises/{exercise.Id}",
			ExerciseRequestBody.Valid("Quiet Name Press"));

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var fetched = await user.GetExerciseAsync(exercise.Id);

		fetched.Name.Should().Be("Quiet Name Press");
	}

	[Fact]
	public async Task GetExerciseAndListExercises_ForCustomAndCatalogExercises_CarryIsCustomTrueAndFalse()
	{
		// Arrange
		await using var user = await SignInAsync("is-custom-owner");

		var custom = await user.CreateAsync(ExerciseRequestBody.Valid("Flagged Raise"));

		// Act
		var customItems = (await user.GetPageAsync("source=mine")).Items;
		var customDetail = await user.GetExerciseAsync(custom.Id);
		var catalogItem = (await user.GetPageAsync("source=catalog&pageSize=1")).Items.Single();
		var catalogDetail = await user.GetExerciseAsync(catalogItem.Id);

		// Assert
		customItems.Should().ContainSingle();
		customItems[0].Id.Should().Be(custom.Id);
		customItems[0].IsCustom.Should().BeTrue();
		customDetail.IsCustom.Should().BeTrue();
		catalogItem.IsCustom.Should().BeFalse();
		catalogDetail.IsCustom.Should().BeFalse();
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
	///		Prepares the target of a PUT or DELETE the caller does not own.
	/// </summary>
	/// <param name="target">
	///		"catalog" for a seeded catalog exercise, "other-user" for a custom exercise <paramref name="owner"/> creates, "unknown" for a GUID no exercise has, or "malformed" for an id that is not a GUID.
	/// </param>
	/// <param name="caller">
	///		The user who sends the request.
	/// </param>
	/// <param name="owner">
	///		Another user, who owns the "other-user" target.
	/// </param>
	/// <returns>
	///		The path to send the request to, the target's id when the target exists, and the session that can read the target.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">
	///		Thrown for any other <paramref name="target"/>.
	/// </exception>
	private static async Task<(string Path, Guid? TargetId, ExerciseApiSession TargetReader)> ArrangeTargetAsync(
		string target,
		ExerciseApiSession caller,
		ExerciseApiSession owner)
	{
		switch (target)
		{
			case "catalog":
			{
				var catalogItem = (await caller.GetPageAsync("source=catalog&pageSize=1")).Items.Single();

				return ($"/api/exercises/{catalogItem.Id}", catalogItem.Id, caller);
			}
			case "other-user":
			{
				var exercise = await owner.CreateAsync(ExerciseRequestBody.Valid("Someone Elses Lift"));

				return ($"/api/exercises/{exercise.Id}", exercise.Id, owner);
			}
			case "unknown":
				return ($"/api/exercises/{Guid.NewGuid()}", null, caller);
			case "malformed":
				return ("/api/exercises/not-a-guid", null, caller);
			default:
				throw new ArgumentOutOfRangeException(
					nameof(target),
					target,
					"No such target.");
		}
	}

	/// <summary>
	///		Asserts that an exercise body holds every field a request body sent, with the name as stored.
	/// </summary>
	/// <param name="actual">
	///		The exercise body the API answered with.
	/// </param>
	/// <param name="sent">
	///		The request body.
	/// </param>
	/// <param name="expectedName">
	///		The name the exercise should carry: the sent name, trimmed.
	/// </param>
	private static void AssertFieldsEqual(
		JsonNode actual,
		JsonObject sent,
		string expectedName)
	{
		actual["name"]!.GetValue<string>().Should().Be(expectedName);

		foreach (var field in ExerciseRequestBody.FieldKeys.Where(key =>
			key != "name"))
		{
			JsonNode.DeepEquals(
				actual[field],
				sent[field])
				.Should()
				.BeTrue($"{field} should be {sent[field]?.ToJsonString()}, not {actual[field]?.ToJsonString()}");
		}
	}
}
