using System.Net;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers how GET /api/exercises lists custom exercises against a real SQL Server database: the caller's own beside the catalog, never another user's, the source filter, and name search through the Name column's collation.
///		The class has its own database; every test signs in as subjects no other test here uses, and reads only the custom exercises it created and catalog rows from the seed.
/// </summary>
public class CustomExerciseListTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	private const int CatalogSize = 876;

	[Fact]
	public async Task ListExercises_WithCustomExercisesOfTwoUsers_ReturnsTheCatalogAndTheCallersOwnButNeverTheOtherUsers()
	{
		// Arrange
		await using var userA = await SignInAsync("list-owner-a");
		await using var userB = await SignInAsync("list-owner-b");

		var ownIds = await CreateEachAsync(
			userA,
			"Aaa First Own Lift",
			"Middle Own Lift",
			"Zzz Last Own Lift");

		var otherIds = await CreateEachAsync(
			userB,
			"Aaa First Other Lift",
			"Middle Other Lift",
			"Zzz Last Other Lift");

		// Act
		var (items, totalCount) = await userA.GetAllItemsAsync(string.Empty);

		// Assert
		totalCount.Should().Be(CatalogSize + ownIds.Count);
		items.Should().HaveCount(totalCount);

		var listedIds = items
			.Select(item =>
				item.Id)
			.ToList();

		listedIds.Should().OnlyHaveUniqueItems();
		listedIds.Should().Contain(ownIds);
		listedIds.Should().NotContain(otherIds);
	}

	[Fact]
	public async Task ListExercises_WithSourceCatalog_ReturnsOnlyTheCatalog()
	{
		// Arrange
		await using var userA = await SignInAsync("source-catalog-a");
		await using var userB = await SignInAsync("source-catalog-b");

		await CreateEachAsync(
			userA,
			"Catalog Filter Own Lift");

		await CreateEachAsync(
			userB,
			"Catalog Filter Other Lift");

		// Act
		var (items, totalCount) = await userA.GetAllItemsAsync("source=catalog");

		// Assert
		totalCount.Should().Be(CatalogSize);
		items.Should().HaveCount(CatalogSize);
		items.Should().OnlyContain(item =>
			!item.IsCustom);
	}

	[Fact]
	public async Task ListExercises_WithSourceMine_ReturnsExactlyTheCallersOwn()
	{
		// Arrange
		await using var userA = await SignInAsync("source-mine-a");
		await using var userB = await SignInAsync("source-mine-b");

		var ownIds = await CreateEachAsync(
			userA,
			"Mine Filter Own Lift",
			"Mine Filter Own Press");

		await CreateEachAsync(
			userB,
			"Mine Filter Other Lift");

		// Act
		var (items, totalCount) = await userA.GetAllItemsAsync("source=mine");

		// Assert
		totalCount.Should().Be(ownIds.Count);
		items
			.Select(item =>
				item.Id)
			.Should()
			.BeEquivalentTo(ownIds);
		items.Should().OnlyContain(item =>
			item.IsCustom);
	}

	[Theory]
	[InlineData("")]
	[InlineData("Mine")]
	[InlineData("all")]
	[InlineData("x")]
	public async Task ListExercises_WithInvalidSource_ReturnsValidationProblemForSource(string source)
	{
		// Arrange
		await using var user = await SignInAsync($"invalid-source-{(source.Length == 0 ? "empty" : source)}");

		// Act
		using var response = await user.SendAsync(
			HttpMethod.Get,
			"/api/exercises?source=" + Uri.EscapeDataString(source));

		var responseBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
		ExerciseApiJson.ErrorKeys(responseBody).Should().Contain("source");
	}

	[Theory]
	[InlineData("éLAN")]
	[InlineData("ÉLAN SQ")]
	public async Task ListExercises_WithSearchInAnotherCaseOfANonAsciiName_ReturnsTheExercise(string search)
	{
		// Arrange
		await using var user = await SignInAsync($"search-elan-{search.Length}");

		var exercise = await user.CreateAsync(ExerciseRequestBody.Valid("Élan Squat"));

		// Act
		var page = await user.GetPageAsync("source=mine&search=" + Uri.EscapeDataString(search));

		// Assert
		page.TotalCount.Should().Be(1);
		page.Items.Should().ContainSingle();
		page.Items[0].Id.Should().Be(exercise.Id);
	}

	[Fact]
	public async Task ListExercises_WithSearchLackingTheNamesAccent_ReturnsNothing()
	{
		// Arrange
		await using var user = await SignInAsync("search-elan-unaccented");

		await user.CreateAsync(ExerciseRequestBody.Valid("Élan Squat"));

		// Act
		var page = await user.GetPageAsync("search=Elan");

		// Assert
		page.TotalCount.Should().Be(0);
		page.Items.Should().BeEmpty();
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
	///		Creates one valid custom exercise per name for <paramref name="user"/>.
	/// </summary>
	/// <param name="user">
	///		The owner.
	/// </param>
	/// <param name="names">
	///		The names.
	/// </param>
	/// <returns>
	///		The ids of the created exercises, in the order of <paramref name="names"/>.
	/// </returns>
	private static async Task<IReadOnlyList<Guid>> CreateEachAsync(
		ExerciseApiSession user,
		params string[] names)
	{
		var ids = new List<Guid>();

		foreach (var name in names)
		{
			var exercise = await user.CreateAsync(ExerciseRequestBody.Valid(name));

			ids.Add(exercise.Id);
		}

		return ids;
	}
}
