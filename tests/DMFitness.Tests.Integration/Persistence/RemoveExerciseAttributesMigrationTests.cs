using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the migration RemoveExerciseAttributes reverted from a seeded database and applied to it again.
///		The reference for the reverted schema is a second database brought to AddCustomExercises from AddDataProtectionKeys, which never ran RemoveExerciseAttributes.
///		Each test gets its own database, created before the test and dropped after it; a test that needs a second database creates and drops it itself.
/// </summary>
public class RemoveExerciseAttributesMigrationTests
	: IAsyncLifetime
{
	private const int CatalogSize = 876;

	private SqlServerTestDatabase? _database;

	private SqlServerTestDatabase Database =>
		_database ?? throw new InvalidOperationException("The test database was not created.");

	/// <summary>
	///		Creates this test's empty database.
	/// </summary>
	/// <returns>
	///		A task that completes when the database exists.
	/// </returns>
	public async ValueTask InitializeAsync()
	{
		_database = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);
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
	public async Task MigrateToAsync_AddCustomExercisesFromSeededLatest_RestoresTheColumnSetOfAddCustomExercises()
	{
		// Arrange
		await using var referenceDatabase = await CreateReferenceDatabaseAsync();

		var expectedColumns = await ExerciseSchema.ReadColumnsAsync(
			referenceDatabase.ConnectionString,
			TestContext.Current.CancellationToken);

		await MigrateToLatestAsync();

		// Act
		await RevertToAddCustomExercisesAsync();

		// Assert
		var actualColumns = await ExerciseSchema.ReadColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		applied.Should().EndWith(ExerciseMigrations.AddCustomExercises);

		// Down re-adds the columns at the end of the table, so they compare as a set: without strict ordering, each column is matched by its value, not its position.
		actualColumns.Should().BeEquivalentTo(expectedColumns);
	}

	[Fact]
	public async Task MigrateToAsync_AddCustomExercisesFromSeededLatest_RestoresTheIndexesOfAddCustomExercises()
	{
		// Arrange
		await using var referenceDatabase = await CreateReferenceDatabaseAsync();

		var expectedIndexes = await ExerciseSchema.ReadIndexesAsync(
			referenceDatabase.ConnectionString,
			TestContext.Current.CancellationToken);

		await MigrateToLatestAsync();

		// Act
		await RevertToAddCustomExercisesAsync();

		// Assert
		var actualIndexes = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		actualIndexes.Should().BeEquivalentTo(expectedIndexes);
	}

	[Fact]
	public async Task MigrateToAsync_AddCustomExercisesFromSeededLatest_KeepsEverySeededRowWithEmptyLevelAndCategory()
	{
		// Arrange
		var expected = ExerciseSeedFile.Records
			.OrderBy(
				record =>
					record.SourceId,
				StringComparer.Ordinal)
			.ToList();

		await MigrateToLatestAsync();

		// Act
		await RevertToAddCustomExercisesAsync();

		// Assert
		var actual = (await ExerciseTable.ReadAllAsync(
				Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.Select(row =>
				row.Fields)
			.OrderBy(
				fields =>
					fields.SourceId,
				StringComparer.Ordinal)
			.ToList();

		var retired = await ExerciseTable.ReadRetiredColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		actual.Should().HaveCount(CatalogSize);
		actual.Should().BeEquivalentTo(
			expected,
			options =>
				options.WithStrictOrdering());
		retired.Should().HaveCount(CatalogSize);
		retired.Should().OnlyContain(row =>
			row.Level == string.Empty
			&& row.Category == string.Empty
			&& row.Force == null
			&& row.Mechanic == null
			&& row.Equipment == null);
	}

	[Fact]
	public async Task MigrateToAsync_AddCustomExercisesFromSeededLatest_LeavesNoDefaultConstraintAsAddCustomExercisesHasNone()
	{
		// Arrange
		await using var referenceDatabase = await CreateReferenceDatabaseAsync();

		var referenceDefaults = await ExerciseSchema.ReadDefaultConstraintsAsync(
			referenceDatabase.ConnectionString,
			TestContext.Current.CancellationToken);

		await MigrateToLatestAsync();

		// Act
		await RevertToAddCustomExercisesAsync();

		// Assert
		var actualDefaults = await ExerciseSchema.ReadDefaultConstraintsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		referenceDefaults.Should().BeEmpty();
		actualDefaults.Should().BeEmpty();
	}

	[Fact]
	public async Task MigrateAsync_AfterRevertingToAddCustomExercises_AppliesTheLatestMigrationAgainAndLeavesTheNineColumns()
	{
		// Arrange
		await MigrateToLatestAsync();

		await RevertToAddCustomExercisesAsync();

		// Act
		await MigrateToLatestAsync();

		// Assert
		var columnNames = (await ExerciseSchema.ReadColumnsAsync(
				Database.ConnectionString,
				TestContext.Current.CancellationToken))
			.Select(column =>
				column.Name)
			.ToList();

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		var rows = await ExerciseTable.ReadAllAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		applied.Should().EndWith(ExerciseMigrations.Latest);
		applied.Should().Contain(ExerciseMigrations.RemoveExerciseAttributes);
		columnNames.Should().BeEquivalentTo(ExerciseMigrations.LatestColumnNames);
		rows.Should().HaveCount(CatalogSize);
	}

	/// <summary>
	///		Creates a second database and brings it to AddCustomExercises holding the catalog, without ever applying RemoveExerciseAttributes.
	/// </summary>
	/// <returns>
	///		The database, which the caller disposes to drop it.
	/// </returns>
	private static async Task<SqlServerTestDatabase> CreateReferenceDatabaseAsync()
	{
		var referenceDatabase = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		try
		{
			await ExerciseMigrations.MigrateToAddCustomExercisesWithCatalogAsync(
				referenceDatabase,
				TestContext.Current.CancellationToken);
		}
		catch
		{
			await referenceDatabase.DisposeAsync();

			throw;
		}

		return referenceDatabase;
	}

	/// <summary>
	///		Migrates this test's database to the latest migration, which seeds the catalog when it is missing.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is migrated.
	/// </returns>
	private async Task MigrateToLatestAsync()
	{
		await using var context = Database.CreateContext();

		await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Reverts this test's database to AddCustomExercises, which runs the Down of RemoveExerciseAttributes on the seeded table.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is at AddCustomExercises.
	/// </returns>
	private Task RevertToAddCustomExercisesAsync() =>
		ExerciseMigrations.MigrateToAsync(
			Database,
			ExerciseMigrations.AddCustomExercises,
			TestContext.Current.CancellationToken);
}
