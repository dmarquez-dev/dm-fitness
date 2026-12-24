using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the shape of dbo.Exercises after the latest migration, read from the SQL Server catalog views.
///		Each test gets its own database, migrated before the test and dropped after it.
/// </summary>
public class ExerciseSchemaTests
	: IAsyncLifetime
{
	private SqlServerTestDatabase? _database;

	private SqlServerTestDatabase Database =>
		_database ?? throw new InvalidOperationException("The test database was not created.");

	/// <summary>
	///		Creates this test's database and migrates it to the latest migration.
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
	public async Task ReadColumns_AfterLatestMigration_HasExactlyTheNineColumnsOfRemoveExerciseAttributes()
	{
		// Act
		var columnNames = (await ExerciseSchema.ReadColumnsAsync(
				Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.Select(column =>
				column.Name)
			.ToList();

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		// Assert
		applied.Should().EndWith(ExerciseMigrations.Latest);
		applied.Should().Contain(ExerciseMigrations.RemoveExerciseAttributes);
		columnNames.Should().BeEquivalentTo(
		[
			"Id",
			"SourceId",
			"OwnerSubject",
			"Name",
			"PrimaryMuscles",
			"SecondaryMuscles",
			"Instructions",
			"CreatedAt",
			"UpdatedAt"
		]);
	}

	[Fact]
	public async Task ReadColumns_AfterLatestMigration_GivesTheFourChangedColumnsTheContractShape()
	{
		// Arrange
		var databaseCollation = await ExerciseSchema.ReadDatabaseCollationAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Act
		var columns = await ExerciseSchema.ReadColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Assert
		columns.Should().ContainEquivalentOf(
			new ExerciseColumn(
				"OwnerSubject",
				"nvarchar",
				255,
				true,
				"Latin1_General_100_BIN2"));

		columns.Should().ContainEquivalentOf(
			new ExerciseColumn(
				"SourceId",
				"nvarchar",
				100,
				true,
				databaseCollation));

		columns.Should().ContainEquivalentOf(
			new ExerciseColumn(
				"Name",
				"nvarchar",
				100,
				false,
				"Latin1_General_100_CI_AS_SC"));

		columns.Should().ContainEquivalentOf(
			new ExerciseColumn(
				"UpdatedAt",
				"datetimeoffset",
				10,
				true,
				null));
	}

	[Fact]
	public async Task ReadIndexes_AfterLatestMigration_HasTheContractsTwoUniqueFilteredIndexes()
	{
		// Act
		var indexes = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Assert
		indexes.Should().ContainEquivalentOf(
			new ExerciseIndex(
				"IX_Exercises_SourceId",
				true,
				"([SourceId] IS NOT NULL)",
				["SourceId"],
				[]));

		indexes.Should().ContainEquivalentOf(
			new ExerciseIndex(
				"IX_Exercises_OwnerSubject_Name",
				true,
				"([OwnerSubject] IS NOT NULL)",
				["OwnerSubject", "Name"],
				[]));
	}

	[Fact]
	public async Task ReadIndexes_AfterLatestMigration_HasAnUnfilteredIndexLedByNameThatCarriesOwnerSubject()
	{
		// Act
		var indexes = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Assert
		indexes.Should().Contain(index =>
			index.Filter == null
			&& index.KeyColumns.Count > 0
			&& index.KeyColumns[0] == "Name"
			&& (index.KeyColumns.Contains("OwnerSubject") || index.IncludedColumns.Contains("OwnerSubject")));
	}
}
