using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the unique indexes of dbo.Exercises after the latest migration, by inserting rows with plain SQL so that only the database's constraints decide.
///		Each test gets its own database, migrated and seeded before the test and dropped after it.
/// </summary>
public class ExerciseConstraintTests
	: IAsyncLifetime
{
	private const int DuplicateKeyError = 2601;

	private SqlServerTestDatabase? _database;

	private SqlServerTestDatabase Database =>
		_database ?? throw new InvalidOperationException("The test database was not created.");

	/// <summary>
	///		Creates this test's database and migrates it to the latest migration, which seeds the catalog.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is migrated.
	/// </returns>
	public async ValueTask InitializeAsync()
	{
		_database = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		await using var context = _database.CreateContext();

		await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Drops this test's database.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is gone.
	/// </returns>
	public async ValueTask DisposeAsync()
	{
		if (_database is not null)
		{
			await _database.DisposeAsync();
		}

		GC.SuppressFinalize(this);
	}

	[Fact]
	public async Task Insert_WithTheSourceIdOfASeededRow_FailsWithDuplicateKeyOnTheSourceIdIndex()
	{
		// Arrange
		var seededSourceId = ExerciseSeedFile.Records[0].SourceId;

		// Act
		var act = () =>
			InsertAsync(
				seededSourceId,
				null,
				"Duplicate Catalog Row");

		// Assert
		await ShouldFailWithDuplicateKeyOn(
			act,
			"IX_Exercises_SourceId");
	}

	[Fact]
	public async Task Insert_TwoRowsWithNullSourceId_StoresBoth()
	{
		// Arrange
		var ownerSubject = NewOwnerSubject();

		// Act
		var firstId = await InsertAsync(
			null,
			ownerSubject,
			"First Custom Row");

		var secondId = await InsertAsync(
			null,
			ownerSubject,
			"Second Custom Row");

		// Assert
		var stored = await ReadStoredAsync();

		stored
			.Where(row =>
				row.SourceId == null)
			.Select(row =>
				row.Id)
			.Should()
			.BeEquivalentTo([firstId, secondId]);
	}

	[Theory]
	[InlineData("Cable Fly", "cable fly")]
	[InlineData("Élan Squat", "ÉLAN SQUAT")]
	public async Task Insert_SameOwnerAndNameDifferingOnlyInLetterCase_FailsWithDuplicateKeyOnTheOwnerNameIndex(
		string firstName,
		string secondName)
	{
		// Arrange
		var ownerSubject = NewOwnerSubject();

		await InsertAsync(
			null,
			ownerSubject,
			firstName);

		// Act
		var act = () =>
			InsertAsync(
				null,
				ownerSubject,
				secondName);

		// Assert
		await ShouldFailWithDuplicateKeyOn(
			act,
			"IX_Exercises_OwnerSubject_Name");
	}

	[Fact]
	public async Task Insert_SameOwnerAndNameDifferingOnlyInAccent_StoresBoth()
	{
		// Arrange
		var ownerSubject = NewOwnerSubject();

		// Act
		await InsertAsync(
			null,
			ownerSubject,
			"Élan Squat");

		await InsertAsync(
			null,
			ownerSubject,
			"Elan Squat");

		// Assert
		var stored = await ReadStoredAsync();

		stored
			.Where(row =>
				row.OwnerSubject == ownerSubject)
			.Select(row =>
				row.Name)
			.Should()
			.BeEquivalentTo(["Élan Squat", "Elan Squat"]);
	}

	[Fact]
	public async Task Insert_SameNameUnderAnotherOwner_StoresBoth()
	{
		// Arrange
		var firstOwner = NewOwnerSubject();
		var secondOwner = NewOwnerSubject();

		// Act
		await InsertAsync(
			null,
			firstOwner,
			"Cable Fly");

		await InsertAsync(
			null,
			secondOwner,
			"Cable Fly");

		// Assert
		var stored = await ReadStoredAsync();

		stored
			.Where(row =>
				row.Name == "Cable Fly")
			.Select(row =>
				row.OwnerSubject)
			.Should()
			.BeEquivalentTo([firstOwner, secondOwner]);
	}

	[Fact]
	public async Task Insert_CustomRowNamedLikeACatalogRow_StoresIt()
	{
		// Arrange
		var catalogName = ExerciseSeedFile.Records[0].Name;
		var ownerSubject = NewOwnerSubject();

		// Act
		var id = await InsertAsync(
			null,
			ownerSubject,
			catalogName);

		// Assert
		var stored = await ReadStoredAsync();

		stored.Should().ContainSingle(row =>
			row.Id == id
			&& row.Name == catalogName
			&& row.OwnerSubject == ownerSubject);
		stored.Should().Contain(row =>
			row.OwnerSubject == null
			&& row.Name == catalogName);
	}

	[Fact]
	public async Task Insert_SameNameUnderOwnersDifferingOnlyInLetterCase_StoresBoth()
	{
		// Act
		await InsertAsync(
			null,
			"user-a",
			"Cable Fly");

		await InsertAsync(
			null,
			"USER-A",
			"Cable Fly");

		// Assert
		var stored = await ReadStoredAsync();

		stored
			.Where(row =>
				row.Name == "Cable Fly")
			.Select(row =>
				row.OwnerSubject)
			.Should()
			.BeEquivalentTo(["user-a", "USER-A"]);
	}

	private static string NewOwnerSubject() =>
		Guid.NewGuid().ToString();

	private static async Task ShouldFailWithDuplicateKeyOn(
		Func<Task<Guid>> act,
		string indexName)
	{
		var exception = (await act.Should().ThrowAsync<SqlException>()).Which;

		exception.Number.Should().Be(DuplicateKeyError);
		exception.Message.Should().Contain(indexName);
	}

	private Task<Guid> InsertAsync(
		string? sourceId,
		string? ownerSubject,
		string name) =>
			ExerciseTable.InsertAsync(
				Database.ConnectionString,
				sourceId,
				ownerSubject,
				name,
				TestContext.Current.CancellationToken);

	private Task<IReadOnlyList<StoredExercise>> ReadStoredAsync() =>
		ExerciseTable.ReadStoredAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);
}
