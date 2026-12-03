using System.Net;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		Covers the exercise endpoints' refusals that happen before the query is dispatched: 401 without a session, 400 for invalid paging or search, and 404 for a malformed id.
///		The factory's database is unreachable, so a 400 or a 404 here proves the request was refused before the database was touched, and any dispatched request fails with a status other than 400.
/// </summary>
public class ExerciseEndpointValidationTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task ListExercises_WithoutSession_ReturnsUnauthorizedProblemWithoutRedirect()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.GetAsync(
			"/api/exercises",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		response.Headers.Location.Should().BeNull();
	}

	[Fact]
	public async Task GetExercise_WithoutSession_ReturnsUnauthorizedProblemWithoutRedirect()
	{
		// Arrange
		using var browser = factory.CreateBrowser();

		// Act
		using var response = await browser.GetAsync(
			$"/api/exercises/{Guid.NewGuid()}",
			TestContext.Current.CancellationToken);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
		response.Headers.Location.Should().BeNull();
	}

	[Fact]
	public async Task ListExercises_WithPageBelowRange_ReturnsValidationProblemForPage()
	{
		// Arrange
		const string path = "/api/exercises?page=0";

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("page");
	}

	[Fact]
	public async Task ListExercises_WithPageAboveRange_ReturnsValidationProblemForPage()
	{
		// Arrange
		const string path = "/api/exercises?page=10001";

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("page");
	}

	[Fact]
	public async Task ListExercises_WithPageSizeBelowRange_ReturnsValidationProblemForPageSize()
	{
		// Arrange
		const string path = "/api/exercises?pageSize=0";

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("pageSize");
	}

	[Fact]
	public async Task ListExercises_WithPageSizeAboveRange_ReturnsValidationProblemForPageSize()
	{
		// Arrange
		const string path = "/api/exercises?pageSize=101";

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("pageSize");
	}

	[Fact]
	public async Task ListExercises_WithNonIntegerPage_ReturnsValidationProblemForPage()
	{
		// Arrange
		const string path = "/api/exercises?page=abc";

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("page");
	}

	[Fact]
	public async Task ListExercises_WithSearchTooLong_ReturnsValidationProblemForSearch()
	{
		// Arrange
		var path = "/api/exercises?search=" + new string(
			'a',
			101);

		// Act
		var (statusCode, mediaType, body) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.BadRequest);
		mediaType.Should().Be("application/problem+json");
		ErrorKeys(body).Should().Contain("search");
	}

	[Fact]
	public async Task ListExercises_WithValuesAtUpperBoundsAndPaddedSearch_IsNotRefusedAsInvalid()
	{
		// Arrange
		var search = " " + new string(
			'a',
			100) + " ";

		var path = "/api/exercises?page=10000&pageSize=100&search=" + Uri.EscapeDataString(search);

		// Act
		var (statusCode, _, _) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().NotBe(HttpStatusCode.BadRequest);
	}

	[Fact]
	public async Task GetExercise_WithMalformedId_ReturnsNotFoundProblem()
	{
		// Arrange
		const string path = "/api/exercises/not-a-guid";

		// Act
		var (statusCode, mediaType, _) = await GetSignedInAsync(path);

		// Assert
		statusCode.Should().Be(HttpStatusCode.NotFound);
		mediaType.Should().Be("application/problem+json");
	}

	/// <summary>
	///		Signs in through the stubbed DM Auth on a host derived from the factory, then sends GET <paramref name="path"/> with the session.
	/// </summary>
	/// <param name="path">
	///		The path and query to request.
	/// </param>
	/// <returns>
	///		The response's status, media type and body.
	/// </returns>
	private async Task<(HttpStatusCode StatusCode, string? MediaType, string Body)> GetSignedInAsync(string path)
	{
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var response = await browser.GetAsync(
			path,
			TestContext.Current.CancellationToken);

		var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

		return (
			response.StatusCode,
			response.Content.Headers.ContentType?.MediaType,
			body);
	}

	/// <summary>
	///		Returns the keys of a ValidationProblem body's errors object.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The keys of errors.
	/// </returns>
	private static IReadOnlyList<string> ErrorKeys(string body)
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
}
