using System.Net;
using DMFitness.Tests.Integration.Common;
using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers Data Protection keys stored by the application's own registration, on a real SQL Server.
/// </summary>
public class DataProtectionKeyStorageTests(
	SqlServerApiFixture fixture)
		: IClassFixture<SqlServerApiFixture>
{
	[Fact]
	public async Task SignIn_WithProductionKeyStorage_StoresKeyInDatabase()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = fixture.Factory.WithDmAuthStub(stub);

		using var browser = host.CreateBrowser();

		// Act
		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		// Assert
		round.Callback.StatusCode.Should().Be(HttpStatusCode.Redirect);

		await using var context = fixture.Database.CreateContext();

		var keyCount = await context.DataProtectionKeys.CountAsync(TestContext.Current.CancellationToken);

		keyCount.Should().BeGreaterThan(0);
	}

	[Fact]
	public async Task GetMe_WithSessionOfAnotherHost_IsAcceptedOnlyOnTheSameDatabase()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var otherDatabase = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		await using (var context = otherDatabase.CreateContext())
		{
			await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
		}

		await using var issuingFactory = new SqlServerApiFactory(fixture.Database.ConnectionString);
		await using var sameDatabaseFactory = new SqlServerApiFactory(fixture.Database.ConnectionString);
		await using var otherDatabaseFactory = new SqlServerApiFactory(otherDatabase.ConnectionString);
		await using var issuingHost = issuingFactory.WithDmAuthStub(stub);

		using var browser = issuingHost.CreateBrowser();

		using var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		using var sameDatabaseClient = sameDatabaseFactory.CreateCookielessClient();
		using var otherDatabaseClient = otherDatabaseFactory.CreateCookielessClient();

		// Act
		using var sameDatabaseResponse = await SignInFlow.GetWithCookiesOfAsync(
			sameDatabaseClient,
			"/api/auth/me",
			round.Callback);

		using var otherDatabaseResponse = await SignInFlow.GetWithCookiesOfAsync(
			otherDatabaseClient,
			"/api/auth/me",
			round.Callback);

		// Assert
		sameDatabaseResponse.StatusCode.Should().Be(HttpStatusCode.OK);
		otherDatabaseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
	}
}
