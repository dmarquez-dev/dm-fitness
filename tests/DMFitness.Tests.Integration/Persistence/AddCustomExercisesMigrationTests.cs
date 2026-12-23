using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the migration AddCustomExercises applied to a database that already holds the catalog, and reverted from one.
///		Every test brings its database to AddCustomExercises explicitly, never to the latest migration, so a later migration cannot change what these tests cover.
///		Each test gets its own database, created before the test and dropped after it; a test that needs a second database creates and drops it itself.
/// </summary>
public class AddCustomExercisesMigrationTests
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
	public async Task MigrateToAsync_AddCustomExercisesFromAddDataProtectionKeysHoldingTheCatalog_KeepsEveryRowFieldForFieldWithNoOwner()
	{
		// Arrange
		await ExerciseMigrations.ApplyScriptAsync(
			Database,
			ExerciseMigrations.AddDataProtectionKeys,
			TestContext.Current.CancellationToken);

		await ExerciseTable.InsertCatalogWithRetiredColumnsAsync(
			Database.ConnectionString,
			ExerciseSeedFile.Records,
			TestContext.Current.CancellationToken);

		var expected = ExerciseSeedFile.Records
			.OrderBy(
				record =>
					record.SourceId,
				StringComparer.Ordinal)
			.ToList();

		var retiredBefore = await ExerciseTable.ReadRetiredColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Act
		await ExerciseMigrations.MigrateToAsync(
			Database,
			ExerciseMigrations.AddCustomExercises,
			TestContext.Current.CancellationToken);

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

		var stored = await ExerciseTable.ReadStoredAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var retiredAfter = await ExerciseTable.ReadRetiredColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		applied.Should().EndWith(ExerciseMigrations.AddCustomExercises);
		actual.Should().HaveCount(CatalogSize);
		actual.Should().BeEquivalentTo(
			expected,
			options =>
				options.WithStrictOrdering());
		stored.Should().OnlyContain(row =>
			row.OwnerSubject == null);
		retiredAfter.Should().Equal(retiredBefore);
	}

	[Fact]
	public async Task MigrateToAsync_AddDataProtectionKeysWithNoCustomRow_RestoresThePreviousColumnsAndIndexes()
	{
		// Arrange
		await using var previousDatabase = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		await ExerciseMigrations.ApplyScriptAsync(
			previousDatabase,
			ExerciseMigrations.AddDataProtectionKeys,
			TestContext.Current.CancellationToken);

		var expectedColumns = await ExerciseSchema.ReadColumnsAsync(
			previousDatabase.ConnectionString,
			TestContext.Current.CancellationToken);

		var expectedIndexes = await ExerciseSchema.ReadIndexesAsync(
			previousDatabase.ConnectionString,
			TestContext.Current.CancellationToken);

		// The seeding that follows the revert inserts every missing catalog row through the current model, which cannot fill the earlier schema's required columns, so the database holds the catalog.
		await ExerciseMigrations.MigrateToAddCustomExercisesWithCatalogAsync(
			Database,
			TestContext.Current.CancellationToken);

		// Act
		await ExerciseMigrations.MigrateToAsync(
			Database,
			ExerciseMigrations.AddDataProtectionKeys,
			TestContext.Current.CancellationToken);

		// Assert
		var actualColumns = await ExerciseSchema.ReadColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var actualIndexes = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		applied.Should().EndWith(ExerciseMigrations.AddDataProtectionKeys);
		actualColumns.Should().BeEquivalentTo(
			expectedColumns,
			options =>
				options.WithStrictOrdering());
		actualIndexes.Should().BeEquivalentTo(
			expectedIndexes,
			options =>
				options.WithStrictOrdering());
	}

	[Fact]
	public async Task MigrateToAsync_AddDataProtectionKeysWithACustomRow_FailsAndChangesNothing()
	{
		// Arrange
		await ExerciseMigrations.MigrateToAddCustomExercisesWithCatalogAsync(
			Database,
			TestContext.Current.CancellationToken);

		await ExerciseTable.InsertWithRetiredColumnsAsync(
			Database.ConnectionString,
			null,
			Guid.NewGuid().ToString(),
			"Cable Fly",
			TestContext.Current.CancellationToken);

		var columnsBefore = await ExerciseSchema.ReadColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var indexesBefore = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var rowsBefore = await ExerciseTable.ReadStoredAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		// Act
		var act = () =>
			ExerciseMigrations.MigrateToAsync(
				Database,
				ExerciseMigrations.AddDataProtectionKeys,
				TestContext.Current.CancellationToken);

		// Assert
		var exception = (await act.Should().ThrowAsync<SqlException>()).Which;

		var columnsAfter = await ExerciseSchema.ReadColumnsAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var indexesAfter = await ExerciseSchema.ReadIndexesAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var rowsAfter = await ExerciseTable.ReadStoredAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		exception.Message.Should().Contain("custom exercises must be removed first");
		applied.Should().EndWith(ExerciseMigrations.AddCustomExercises);
		columnsAfter.Should().BeEquivalentTo(
			columnsBefore,
			options =>
				options.WithStrictOrdering());
		indexesAfter.Should().BeEquivalentTo(
			indexesBefore,
			options =>
				options.WithStrictOrdering());
		rowsAfter.Should().Equal(rowsBefore);
	}
}
