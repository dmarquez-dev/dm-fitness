using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the catalog seeding that runs after every migrate, against a real SQL Server.
///		Every test changes rows, so each one gets its own empty database, created before the test and dropped after it; no test reads another's database.
/// </summary>
public class ExerciseSeedingTests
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
	public async Task MigrateAsync_OnEmptyDatabase_InsertsOneRowPerSeedRecord()
	{
		// Arrange
		var seedIds = ExerciseSeedFile.Records
			.Select(record =>
				record.SourceId)
			.ToList();

		// Act
		await MigrateAsync();

		// Assert
		var rows = await ReadRowsAsync();

		rows.Should().HaveCount(CatalogSize);
		rows
			.Select(row =>
				row.Fields.SourceId)
			.Should()
			.BeEquivalentTo(seedIds);
	}

	[Fact]
	public async Task MigrateAsync_OnEmptyDatabase_LeavesEveryRowWithoutOwnerAndUpdateTime()
	{
		// Act
		await MigrateAsync();

		// Assert
		var stored = await ReadStoredAsync();

		stored.Should().HaveCount(CatalogSize);
		stored.Should().OnlyContain(row =>
			row.OwnerSubject == null
			&& row.UpdatedAt == null);
	}

	[Fact]
	public async Task MigrateAsync_RunASecondTime_InsertsNothingAndLeavesEveryRowUnchanged()
	{
		// Arrange
		await MigrateAsync();

		var before = await ReadRowsAsync();
		var storedBefore = await ReadStoredAsync();

		// Act
		await MigrateAsync();

		// Assert
		var after = await ReadRowsAsync();
		var storedAfter = await ReadStoredAsync();

		after.Should().HaveCount(CatalogSize);
		IdentityBySourceId(after).Should().BeEquivalentTo(IdentityBySourceId(before));
		storedAfter.Should().Equal(storedBefore);
	}

	[Fact]
	public async Task MigrateAsync_RunAgainWithACustomRow_InsertsNothingAndLeavesEveryRowUnchanged()
	{
		// Arrange
		await MigrateAsync();

		await ExerciseTable.InsertAsync(
			Database.ConnectionString,
			null,
			Guid.NewGuid().ToString(),
			"Cable Fly",
			TestContext.Current.CancellationToken);

		var before = await ReadStoredAsync();

		// Act
		await MigrateAsync();

		// Assert
		var after = await ReadStoredAsync();

		after.Should().HaveCount(CatalogSize + 1);
		after.Should().Equal(before);
	}

	[Fact]
	public async Task MigrateAsync_WithOneRowDeleted_RestoresThatRowAndLeavesTheOthersUnchanged()
	{
		// Arrange
		await MigrateAsync();

		var deletedSourceId = ExerciseSeedFile.Records[ExerciseSeedFile.Records.Count / 2].SourceId;

		var deleted = await ExerciseTable.DeleteBySourceIdAsync(
			Database.ConnectionString,
			deletedSourceId,
			TestContext.Current.CancellationToken);

		var before = await ReadRowsAsync();

		// Act
		await MigrateAsync();

		// Assert
		var after = await ReadRowsAsync();

		deleted.Should().Be(1);
		after.Should().HaveCount(CatalogSize);
		after.Should().ContainSingle(row =>
			row.Fields.SourceId == deletedSourceId);
		IdentityBySourceId(after)
			.Where(entry =>
				entry.Key != deletedSourceId)
			.Should()
			.BeEquivalentTo(IdentityBySourceId(before));
	}

	[Fact]
	public async Task Migrate_OnEmptyDatabase_InsertsOneRowPerSeedRecord()
	{
		// Arrange
		await using var context = Database.CreateContext();

		// Act
		context.Database.Migrate();

		// Assert
		var rows = await ReadRowsAsync();

		rows.Should().HaveCount(CatalogSize);
	}

	[Fact]
	public async Task MigrateAsync_OnEmptyDatabase_StoresEverySeedRecordFieldForField()
	{
		// Arrange
		var expected = ExerciseSeedFile.Records
			.OrderBy(
				record =>
					record.SourceId,
				StringComparer.Ordinal)
			.ToList();

		// Act
		await MigrateAsync();

		// Assert
		var actual = (await ReadRowsAsync())
			.Select(row =>
				row.Fields)
			.OrderBy(
				fields =>
					fields.SourceId,
				StringComparer.Ordinal)
			.ToList();

		actual.Should().HaveCount(CatalogSize);
		actual.Should().BeEquivalentTo(
			expected,
			options =>
				options.WithStrictOrdering());
	}

	private async Task MigrateAsync()
	{
		await using var context = Database.CreateContext();

		await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
	}

	private Task<IReadOnlyList<ExerciseRow>> ReadRowsAsync() =>
		ExerciseTable.ReadAllAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

	private Task<IReadOnlyList<StoredExercise>> ReadStoredAsync() =>
		ExerciseTable.ReadStoredAsync(
			Database.ConnectionString,
			TestContext.Current.CancellationToken);

	private static Dictionary<string, (Guid Id, DateTimeOffset CreatedAt)> IdentityBySourceId(IReadOnlyList<ExerciseRow> rows) =>
		rows.ToDictionary(
			row =>
				row.Fields.SourceId,
			row =>
				(row.Id, row.CreatedAt),
			StringComparer.Ordinal);
}
