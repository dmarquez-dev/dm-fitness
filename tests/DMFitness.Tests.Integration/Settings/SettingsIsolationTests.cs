using DMFitness.Tests.Integration.Common.SqlServer;

namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		Covers that one user's saved settings never change what another user's GET /api/settings answers, against a real SQL Server database.
///		The class has its own database holding only the rows its one test writes, so a read that ignored the owner would find the other user's row rather than a row some other test left behind.
/// </summary>
public class SettingsIsolationTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	[Fact]
	public async Task GetSettings_AfterAnotherUserSaves_AnswersEachUserOnlyTheirOwnUnit()
	{
		// Arrange
		await using var first = await SettingsApiSession.SignInAsync(
			fixture.Factory,
			"settings-isolation-first");

		await using var second = await SettingsApiSession.SignInAsync(
			fixture.Factory,
			"settings-isolation-second");

		// Act
		await first.SaveAsync("lb");

		var secondAfterFirstSaved = await second.GetWeightUnitAsync();

		await second.SaveAsync("kg");

		var firstAfterSecondSaved = await first.GetWeightUnitAsync();

		// Assert
		secondAfterFirstSaved.Should().Be("kg");
		firstAfterSecondSaved.Should().Be("lb");
	}
}
