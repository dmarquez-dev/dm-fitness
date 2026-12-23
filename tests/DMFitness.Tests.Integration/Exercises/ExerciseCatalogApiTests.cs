using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Tests.Integration.Common;
using DMFitness.Tests.Integration.Common.SqlServer;
using DMFitness.Tests.Integration.Persistence;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers the exercise catalog endpoints against a real SQL Server database migrated and seeded by the application.
///		Expected values are computed from the embedded seed file and, for ordering, from dbo.Exercises read with plain SQL.
///		The tests only read, so the class shares one database through <see cref="SqlServerApiFixture"/>.
/// </summary>
public class ExerciseCatalogApiTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	private const int CatalogSize = 876;

	private const int LargestPageSize = 100;

	// Missing, unexpected or wrongly-null properties fail deserialization, so a field the API drops cannot pass as a null.
	private static readonly JsonSerializerOptions StrictJsonOptions = new(JsonSerializerDefaults.Web)
	{
		RespectNullableAnnotations = true,
		RespectRequiredConstructorParameters = true,
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
	};

	[Fact]
	public async Task ListExercises_WithNoParameters_ReturnsFirstPageOfTwentyAndCatalogTotal()
	{
		// Arrange
		const string path = "/api/exercises";

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				path));

		// Assert
		page.Page.Should().Be(1);
		page.PageSize.Should().Be(20);
		page.Items.Should().HaveCount(20);
		page.TotalCount.Should().Be(CatalogSize);
	}

	[Fact]
	public async Task ListExercises_WalkingEveryPage_ReturnsEachExerciseOnceOrderedByNameThenId()
	{
		// Arrange
		var expectedIds = (await ExerciseTable.ReadAllAsync(
				fixture.Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.Select(row =>
				row.Id)
			.ToList();

		// Act
		var actualIds = await WithSessionAsync(async browser =>
		{
			var ids = new List<Guid>();

			for (var pageNumber = 1; pageNumber <= 9; pageNumber++)
			{
				var page = await GetPageAsync(
					browser,
					$"/api/exercises?pageSize={LargestPageSize}&page={pageNumber}");

				ids.AddRange(
					page.Items.Select(item =>
						item.Id));
			}

			return ids;
		});

		// Assert
		actualIds.Should().HaveCount(CatalogSize);
		actualIds.Should().OnlyHaveUniqueItems();
		actualIds.Should().Equal(expectedIds);
	}

	[Fact]
	public async Task ListExercises_WithMixedCaseSearch_MatchesNamesContainingItIgnoringCase()
	{
		// Arrange
		var expectedCount = ExerciseSeedFile.Records.Count(record =>
			record.Name.Contains(
				"curl",
				StringComparison.OrdinalIgnoreCase));

		// Act
		var items = await WithSessionAsync(browser =>
			GetAllItemsAsync(
				browser,
				"search=cUrL",
				expectedCount));

		// Assert
		items.Should().HaveCount(expectedCount);
		items.Should().OnlyContain(item =>
			item.Name.Contains(
				"curl",
				StringComparison.OrdinalIgnoreCase));
	}

	[Theory]
	[InlineData("_")]
	[InlineData("%")]
	public async Task ListExercises_WithWildcardCharacterSearch_MatchesTheCharacterLiterally(string search)
	{
		// Arrange
		var expectedCount = ExerciseSeedFile.Records.Count(record =>
			record.Name.Contains(
				search,
				StringComparison.Ordinal));

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				"/api/exercises?search=" + Uri.EscapeDataString(search)));

		// Assert
		expectedCount.Should().Be(0);
		page.TotalCount.Should().Be(0);
		page.Items.Should().BeEmpty();
	}

	[Fact]
	public async Task ListExercises_WithMuscle_MatchesPrimaryMusclesOnly()
	{
		// Arrange
		var expectedCount = ExerciseSeedFile.Records.Count(record =>
			record.PrimaryMuscles.Contains("quadriceps"));

		// Act
		var items = await WithSessionAsync(browser =>
			GetAllItemsAsync(
				browser,
				"muscle=quadriceps",
				expectedCount));

		// Assert
		items.Should().HaveCount(expectedCount);
		items.Should().OnlyContain(item =>
			item.PrimaryMuscles.Contains("quadriceps"));
	}

	[Fact]
	public async Task ListExercises_WithSearchAndMuscle_ReturnsExercisesMatchingBoth()
	{
		// Arrange
		var expectedCount = ExerciseSeedFile.Records.Count(record =>
			record.PrimaryMuscles.Contains("biceps")
			&& record.Name.Contains(
				"curl",
				StringComparison.OrdinalIgnoreCase));

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				"/api/exercises?search=curl&muscle=biceps"));

		// Assert
		expectedCount.Should().BePositive();
		page.TotalCount.Should().Be(expectedCount);
	}

	[Fact]
	public async Task ListExercises_WithSourceCatalog_SerialisesEveryItemWithExactlyTheFourSummaryMembers()
	{
		// Arrange
		var pageCount = (CatalogSize + LargestPageSize - 1) / LargestPageSize;

		// Act
		var items = await WithSessionAsync(async browser =>
		{
			var nodes = new List<JsonNode>();

			for (var pageNumber = 1; pageNumber <= pageCount; pageNumber++)
			{
				using var response = await browser.GetAsync(
					$"/api/exercises?source=catalog&pageSize={LargestPageSize}&page={pageNumber}",
					TestContext.Current.CancellationToken);

				response.StatusCode.Should().Be(HttpStatusCode.OK);

				var page = await ExerciseApiJson.ReadNodeAsync(response);

				nodes.AddRange(
					page["items"]!
						.AsArray()
						.Select(item =>
							item!));
			}

			return nodes;
		});

		// Assert
		items.Should().HaveCount(CatalogSize);
		items.Should().AllSatisfy(item =>
			MemberNames(item)
				.Should()
				.BeEquivalentTo(
				[
					"id",
					"name",
					"primaryMuscles",
					"isCustom"
				]));
	}

	[Fact]
	public async Task GetExercise_ForACatalogExercise_SerialisesExactlyTheSixExerciseMembers()
	{
		// Act
		var detail = await WithSessionAsync(async browser =>
		{
			var catalogItem = (await GetPageAsync(
					browser,
					"/api/exercises?source=catalog&pageSize=1"))
				.Items
				.Single();

			using var response = await browser.GetAsync(
				$"/api/exercises/{catalogItem.Id}",
				TestContext.Current.CancellationToken);

			response.StatusCode.Should().Be(HttpStatusCode.OK);

			return await ExerciseApiJson.ReadNodeAsync(response);
		});

		// Assert
		detail["isCustom"]!.GetValue<bool>().Should().BeFalse();
		MemberNames(detail).Should().BeEquivalentTo(
		[
			"id",
			"name",
			"primaryMuscles",
			"secondaryMuscles",
			"instructions",
			"isCustom"
		]);
	}

	[Fact]
	public async Task ListExercises_WithMuscleOutsideTheVocabulary_ReturnsEmptyPage()
	{
		// Arrange
		const string path = "/api/exercises?muscle=wings";

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				path));

		// Assert
		page.Items.Should().BeEmpty();
		page.TotalCount.Should().Be(0);
	}

	[Fact]
	public async Task ListExercises_WithPagePastTheEnd_ReturnsNoItemsAndTheCatalogTotal()
	{
		// Arrange
		const string path = "/api/exercises?page=1000";

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				path));

		// Assert
		page.Items.Should().BeEmpty();
		page.TotalCount.Should().Be(CatalogSize);
	}

	[Fact]
	public async Task ListExercises_WithLargestPageSize_ReturnsOneHundredItems()
	{
		// Arrange
		var path = $"/api/exercises?pageSize={LargestPageSize}";

		// Act
		var page = await WithSessionAsync(browser =>
			GetPageAsync(
				browser,
				path));

		// Assert
		page.Items.Should().HaveCount(LargestPageSize);
	}

	[Fact]
	public async Task GetExercise_WithIdsFromTheFirstPage_ReturnsEachExerciseAsItsSeedRecord()
	{
		// Arrange
		var sourceIdById = (await ExerciseTable.ReadAllAsync(
				fixture.Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.ToDictionary(
				row =>
					row.Id,
				row =>
					row.Fields.SourceId);

		var seedBySourceId = ExerciseSeedFile.Records.ToDictionary(
			record =>
				record.SourceId,
			StringComparer.Ordinal);

		// Act
		var details = await WithSessionAsync(async browser =>
		{
			var page = await GetPageAsync(
				browser,
				"/api/exercises");

			var exercises = new List<ExerciseDto>();

			foreach (var item in page.Items)
			{
				using var response = await browser.GetAsync(
					$"/api/exercises/{item.Id}",
					TestContext.Current.CancellationToken);

				response.StatusCode.Should().Be(HttpStatusCode.OK);

				exercises.Add(await ReadJsonAsync<ExerciseDto>(response));
			}

			return exercises;
		});

		// Assert
		details.Should().HaveCount(20);

		foreach (var detail in details)
		{
			var sourceId = sourceIdById[detail.Id];

			var actual = new ExerciseFields(
				sourceId,
				detail.Name,
				detail.PrimaryMuscles,
				detail.SecondaryMuscles,
				detail.Instructions);

			actual.Should().BeEquivalentTo(
				seedBySourceId[sourceId],
				options =>
					options.WithStrictOrdering());
		}
	}

	[Fact]
	public async Task GetExercise_WithUnknownId_ReturnsNotFoundProblem()
	{
		// Arrange
		var path = $"/api/exercises/{Guid.NewGuid()}";

		// Act
		var (statusCode, mediaType) = await WithSessionAsync(async browser =>
		{
			using var response = await browser.GetAsync(
				path,
				TestContext.Current.CancellationToken);

			return (response.StatusCode, response.Content.Headers.ContentType?.MediaType);
		});

		// Assert
		statusCode.Should().Be(HttpStatusCode.NotFound);
		mediaType.Should().Be("application/problem+json");
	}

	/// <summary>
	///		Signs in through the stubbed DM Auth on a host derived from the fixture's, then runs <paramref name="act"/> with the signed-in client.
	/// </summary>
	/// <typeparam name="T">
	///		The type of the result.
	/// </typeparam>
	/// <param name="act">
	///		The requests to send with the session.
	/// </param>
	/// <returns>
	///		The result of <paramref name="act"/>.
	/// </returns>
	private async Task<T> WithSessionAsync<T>(Func<HttpClient, Task<T>> act)
	{
		var stub = new DmAuthStub();

		await using var host = fixture.Factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		return await act(browser);
	}

	/// <summary>
	///		Sends GET <paramref name="path"/>, requires 200, and reads the page.
	/// </summary>
	/// <param name="browser">
	///		The signed-in client.
	/// </param>
	/// <param name="path">
	///		The path and query to request.
	/// </param>
	/// <returns>
	///		The page.
	/// </returns>
	private static async Task<ExercisePageDto> GetPageAsync(
		HttpClient browser,
		string path)
	{
		using var response = await browser.GetAsync(
			path,
			TestContext.Current.CancellationToken);

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return await ReadJsonAsync<ExercisePageDto>(response);
	}

	/// <summary>
	///		Walks every page of the filtered list at the largest page size, requiring each page to report <paramref name="expectedTotal"/>.
	/// </summary>
	/// <param name="browser">
	///		The signed-in client.
	/// </param>
	/// <param name="query">
	///		The filter query, without paging.
	/// </param>
	/// <param name="expectedTotal">
	///		The total every page must report.
	/// </param>
	/// <returns>
	///		Every item of every page.
	/// </returns>
	private static async Task<IReadOnlyList<ExerciseSummaryDto>> GetAllItemsAsync(
		HttpClient browser,
		string query,
		int expectedTotal)
	{
		var items = new List<ExerciseSummaryDto>();
		var pageCount = Math.Max(
			1,
			(expectedTotal + LargestPageSize - 1) / LargestPageSize);

		for (var pageNumber = 1; pageNumber <= pageCount; pageNumber++)
		{
			var page = await GetPageAsync(
				browser,
				$"/api/exercises?{query}&pageSize={LargestPageSize}&page={pageNumber}");

			page.TotalCount.Should().Be(expectedTotal);

			items.AddRange(page.Items);
		}

		return items;
	}

	/// <summary>
	///		Returns the member names of a JSON object, in body order.
	/// </summary>
	/// <param name="node">
	///		The JSON object.
	/// </param>
	/// <returns>
	///		The member names.
	/// </returns>
	private static List<string> MemberNames(JsonNode node) =>
		[
			.. node
				.AsObject()
				.Select(member =>
					member.Key)
		];

	private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response) =>
		await response.Content.ReadFromJsonAsync<T>(
			StrictJsonOptions,
			TestContext.Current.CancellationToken)
			?? throw new InvalidOperationException($"The response body is not a {typeof(T).Name}.");
}
