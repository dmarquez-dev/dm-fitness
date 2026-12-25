using System.Net;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;
using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		Covers GET and PUT /api/settings against a real SQL Server database: the default unit, the first and later saves, validation, a body that names another owner, authentication and the anti-forgery header.
///		Isolation between two users' reads is in <see cref="SettingsIsolationTests"/>, whose database holds no other test's rows.
///		What is stored is read back with plain SQL, independently of the application's repository.
///		The class has its own database; every test signs in as subjects no other test here uses.
/// </summary>
public class SettingsApiTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	private const string AntiForgeryTitle = "The X-Requested-With header is missing or invalid.";

	/// <summary>
	///		Gets the nine PUT bodies whose weightUnit is absent, null, or a string other than exactly "kg" or "lb", each with a name that makes the subjects of its cases unique.
	/// </summary>
	public static TheoryData<string, string> InvalidBodies { get; } = new()
	{
		{ "upper-kg", """{"weightUnit":"KG"}""" },
		{ "title-kg", """{"weightUnit":"Kg"}""" },
		{ "upper-lb", """{"weightUnit":"LB"}""" },
		{ "pounds", """{"weightUnit":"pounds"}""" },
		{ "kg-trailing-space", """{"weightUnit":"kg "}""" },
		{ "lb-leading-space", """{"weightUnit":" lb"}""" },
		{ "empty", """{"weightUnit":""}""" },
		{ "null", """{"weightUnit":null}""" },
		{ "absent", "{}" }
	};

	[Fact]
	public async Task GetSettings_WithNoSettingsRecord_ReturnsOnlyWeightUnitKilogramsAndWritesNoRow()
	{
		// Arrange
		await using var user = await SignInAsync("settings-get-default");

		// Act
		using var response = await user.GetAsync();

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		SettingsApiSession.MemberNames(body).Should().Equal("weightUnit");
		SettingsApiSession.ReadWeightUnit(body).Should().Be("kg");

		(await ReadOwnedAsync(user.Subject)).Should().BeEmpty();
	}

	[Fact]
	public async Task UpdateSettings_FirstSaveOfPounds_ReturnsOnlyWeightUnitPoundsAndCreatesOneRowWithoutUpdatedAt()
	{
		// Arrange
		await using var user = await SignInAsync("settings-first-save");

		// Act
		using var response = await user.PutAsync("""{"weightUnit":"lb"}""");

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		SettingsApiSession.MemberNames(body).Should().Equal("weightUnit");
		SettingsApiSession.ReadWeightUnit(body).Should().Be("lb");

		var rows = await ReadOwnedAsync(user.Subject);

		rows.Should().ContainSingle();
		rows[0].WeightUnit.Should().Be("lb");
		rows[0].UpdatedAt.Should().BeNull();
	}

	[Fact]
	public async Task UpdateSettings_SecondSaveOfAnotherUnit_ReturnsItAndUpdatesTheSameRow()
	{
		// Arrange
		await using var user = await SignInAsync("settings-second-save");

		await user.SaveAsync("lb");

		var first = (await ReadOwnedAsync(user.Subject)).Should().ContainSingle().Which;

		// Act
		using var response = await user.PutAsync("""{"weightUnit":"kg"}""");

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		SettingsApiSession.ReadWeightUnit(body).Should().Be("kg");

		var rows = await ReadOwnedAsync(user.Subject);

		rows.Should().ContainSingle();
		rows[0].Id.Should().Be(first.Id);
		rows[0].WeightUnit.Should().Be("kg");
		rows[0].UpdatedAt.Should().NotBeNull();
	}

	[Fact]
	public async Task UpdateSettings_SavingTheUnitAlreadySaved_ReturnsItAndLeavesTheRowUnchanged()
	{
		// Arrange
		await using var user = await SignInAsync("settings-repeat-save");

		await user.SaveAsync("lb");

		var before = (await ReadOwnedAsync(user.Subject)).Should().ContainSingle().Which;

		// Act
		using var response = await user.PutAsync("""{"weightUnit":"lb"}""");

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		SettingsApiSession.ReadWeightUnit(body).Should().Be("lb");

		(await ReadOwnedAsync(user.Subject)).Should().Equal(before);
	}

	[Fact]
	public async Task GetSettings_AfterSavingPounds_ReturnsPounds()
	{
		// Arrange
		await using var user = await SignInAsync("settings-get-after-save");

		await user.SaveAsync("lb");

		// Act
		using var response = await user.GetAsync();

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);
		SettingsApiSession.ReadWeightUnit(body).Should().Be("lb");
	}

	[Theory]
	[MemberData(nameof(InvalidBodies))]
	public async Task UpdateSettings_WithInvalidWeightUnitForUserWithoutSettings_ReturnsValidationProblemOnWeightUnitAndWritesNoRow(
		string caseName,
		string json)
	{
		// Arrange
		await using var user = await SignInAsync($"settings-invalid-new-{caseName}");

		// Act
		using var response = await user.PutAsync(json);

		var body = await ReadBodyAsync(response);

		// Assert
		AssertValidationProblemOnWeightUnit(
			response,
			body);

		(await ReadOwnedAsync(user.Subject)).Should().BeEmpty();
	}

	[Theory]
	[MemberData(nameof(InvalidBodies))]
	public async Task UpdateSettings_WithInvalidWeightUnitAfterSavingPounds_ReturnsValidationProblemAndLeavesTheSavedRecordUnchanged(
		string caseName,
		string json)
	{
		// Arrange
		await using var user = await SignInAsync($"settings-invalid-saved-{caseName}");

		await user.SaveAsync("lb");

		var before = (await ReadOwnedAsync(user.Subject)).Should().ContainSingle().Which;

		// Act
		using var response = await user.PutAsync(json);

		var body = await ReadBodyAsync(response);

		// Assert
		AssertValidationProblemOnWeightUnit(
			response,
			body);

		(await user.GetWeightUnitAsync()).Should().Be("lb");

		var after = (await ReadOwnedAsync(user.Subject)).Should().ContainSingle().Which;

		after.WeightUnit.Should().Be("lb");
		after.UpdatedAt.Should().Be(before.UpdatedAt);
		after.Should().Be(before);
	}

	[Fact]
	public async Task UpdateSettings_WithAnotherUsersSubjectAsOwnerSubjectInTheBody_SavesForTheCallerOnly()
	{
		// Arrange
		await using var caller = await SignInAsync("settings-forged-owner-caller");
		await using var named = await SignInAsync("settings-forged-owner-named");

		var json = JsonSerializer.Serialize(
			new Dictionary<string, string>
			{
				["weightUnit"] = "lb",
				["ownerSubject"] = named.Subject
			});

		// Act
		using var response = await caller.PutAsync(json);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		(await named.GetWeightUnitAsync()).Should().Be("kg");
		(await ReadOwnedAsync(named.Subject)).Should().BeEmpty();

		(await ReadOwnedAsync(caller.Subject))
			.Should()
			.ContainSingle()
			.Which
			.WeightUnit
			.Should()
			.Be("lb");
	}

	[Fact]
	public async Task GetSettings_WithoutSession_ReturnsUnauthorized()
	{
		// Arrange
		using var browser = fixture.Factory.CreateBrowser();

		// Act
		using var response = await SettingsApiSession.SendAsync(
			browser,
			HttpMethod.Get,
			null,
			withRequestedWith: true);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
	}

	[Fact]
	public async Task UpdateSettings_WithoutSessionWithRequestedWith_ReturnsUnauthorizedAndWritesNoRow()
	{
		// Arrange
		using var browser = fixture.Factory.CreateBrowser();

		var countBefore = await UserSettingsTable.CountAsync(fixture.Database.ConnectionString);

		// Act
		using var response = await SettingsApiSession.SendAsync(
			browser,
			HttpMethod.Put,
			"""{"weightUnit":"lb"}""",
			withRequestedWith: true);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

		(await UserSettingsTable.CountAsync(fixture.Database.ConnectionString)).Should().Be(countBefore);
	}

	[Fact]
	public async Task UpdateSettings_WithSessionWithoutRequestedWith_ReturnsAntiForgeryProblemAndKeepsTheSavedUnit()
	{
		// Arrange
		await using var user = await SignInAsync("settings-csrf");

		await user.SaveAsync("lb");

		// Act
		using var response = await user.PutAsync(
			"""{"weightUnit":"kg"}""",
			withRequestedWith: false);

		var body = await ReadBodyAsync(response);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		ReadTitle(body).Should().Be(AntiForgeryTitle);

		(await user.GetWeightUnitAsync()).Should().Be("lb");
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
	private Task<SettingsApiSession> SignInAsync(string subject) =>
		SettingsApiSession.SignInAsync(
			fixture.Factory,
			subject);

	/// <summary>
	///		Reads the rows of dbo.UserSettings that <paramref name="ownerSubject"/> owns, with plain SQL.
	/// </summary>
	/// <param name="ownerSubject">
	///		The owner's DM Auth "sub".
	/// </param>
	/// <returns>
	///		The rows.
	/// </returns>
	private Task<IReadOnlyList<StoredUserSettings>> ReadOwnedAsync(string ownerSubject) =>
		UserSettingsTable.ReadOwnedAsync(
			fixture.Database.ConnectionString,
			ownerSubject);

	/// <summary>
	///		Reads a response's body as a string.
	/// </summary>
	/// <param name="response">
	///		The response.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	private static Task<string> ReadBodyAsync(HttpResponseMessage response) =>
		response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

	/// <summary>
	///		Asserts that a response is a 400 ValidationProblem whose errors have exactly the key "weightUnit".
	/// </summary>
	/// <param name="response">
	///		The response.
	/// </param>
	/// <param name="body">
	///		The response's body.
	/// </param>
	private static void AssertValidationProblemOnWeightUnit(
		HttpResponseMessage response,
		string body)
	{
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		(response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");

		using var document = JsonDocument.Parse(body);

		document.RootElement
			.GetProperty("errors")
			.EnumerateObject()
			.Select(error =>
				error.Name)
			.Should()
			.Equal("weightUnit");
	}

	/// <summary>
	///		Returns the title of a ProblemDetails body, or null when it has none.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The title.
	/// </returns>
	private static string? ReadTitle(string body)
	{
		using var document = JsonDocument.Parse(body);

		return document.RootElement.TryGetProperty(
			"title",
			out var title)
			? title.GetString()
			: null;
	}
}
