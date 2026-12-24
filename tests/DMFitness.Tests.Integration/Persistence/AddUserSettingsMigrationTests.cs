using System.Data;
using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Covers the migration AddUserSettings: the shape of dbo.UserSettings at the latest migration, read from the SQL Server catalog views, the constraints that decide which rows it accepts, inserted with plain SQL, and the Down that drops it.
///		Each test gets its own database, migrated to the latest migration before the test and dropped after it.
/// </summary>
public class AddUserSettingsMigrationTests
	: IAsyncLifetime
{
	private const int DuplicateKeyError = 2601;

	private const int ConstraintConflictError = 547;

	private const string BinaryCollation = "Latin1_General_100_BIN2";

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
	public async Task ReadColumns_AfterLatestMigration_HasExactlyTheFiveColumnsWithTheirTypeLengthNullabilityAndCollation()
	{
		// Arrange
		// Character lengths are in characters; uniqueidentifier and datetimeoffset state their storage size in bytes.
		(string Name, string Type, int MaxLength, bool IsNullable, string? Collation)[] expected =
		[
			("CreatedAt", "datetimeoffset", 10, false, null),
			("Id", "uniqueidentifier", 16, false, null),
			("OwnerSubject", "nvarchar", 255, false, BinaryCollation),
			("UpdatedAt", "datetimeoffset", 10, true, null),
			("WeightUnit", "nvarchar", 2, false, BinaryCollation)
		];

		// Act
		var columns = await ReadColumnsAsync();

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		// Assert
		applied.Should().EndWith(ExerciseMigrations.Latest);
		columns.Should().BeEquivalentTo(expected);
	}

	[Fact]
	public async Task ReadIndexes_AfterLatestMigration_HasExactlyThePrimaryKeyOnIdAndTheUniqueUnfilteredIndexOnOwnerSubject()
	{
		// Arrange
		(string Name, bool IsPrimaryKey, bool IsUnique, string? Filter, string Columns)[] expected =
		[
			("IX_UserSettings_OwnerSubject", false, true, null, "OwnerSubject"),
			("PK_UserSettings", true, true, null, "Id")
		];

		// Act
		var indexes = await ReadIndexesAsync();

		// Assert
		indexes.Should().BeEquivalentTo(expected);
	}

	[Fact]
	public async Task Insert_SecondRowForTheSameOwnerSubject_FailsWithDuplicateKeyOnTheOwnerSubjectIndex()
	{
		// Arrange
		const string ownerSubject = "migration-duplicate-owner";

		await InsertAsync(
			ownerSubject,
			"kg");

		// Act
		var act = () =>
			InsertAsync(
				ownerSubject,
				"lb");

		// Assert
		var exception = (await act.Should().ThrowAsync<SqlException>()).Which;

		exception.Number.Should().Be(DuplicateKeyError);
		exception.Message.Should().Contain("IX_UserSettings_OwnerSubject");
	}

	[Fact]
	public async Task Insert_KilogramsAndPoundsForTwoOwnerSubjects_StoresBoth()
	{
		// Arrange
		const string kilogramsOwner = "migration-kilograms-owner";
		const string poundsOwner = "migration-pounds-owner";

		// Act
		await InsertAsync(
			kilogramsOwner,
			"kg");

		await InsertAsync(
			poundsOwner,
			"lb");

		// Assert
		var stored = await ReadStoredUnitsAsync();

		stored.Should().BeEquivalentTo(
		[
			(kilogramsOwner, "kg"),
			(poundsOwner, "lb")
		]);
	}

	[Theory]
	[InlineData("KG")]
	[InlineData("Lb")]
	[InlineData("st")]
	[InlineData("")]
	public async Task Insert_WithAWeightUnitOtherThanExactlyKilogramsOrPounds_FailsWithConstraintConflictOnTheWeightUnitCheck(string weightUnit)
	{
		// Arrange
		const string ownerSubject = "migration-rejected-unit-owner";

		// Act
		var act = () =>
			InsertAsync(
				ownerSubject,
				weightUnit);

		// Assert
		var exception = (await act.Should().ThrowAsync<SqlException>()).Which;

		exception.Number.Should().Be(ConstraintConflictError);
		exception.Message.Should().Contain("CK_UserSettings_WeightUnit");
	}

	[Fact]
	public async Task MigrateToAsync_RemoveExerciseAttributesFromLatest_DropsTheUserSettingsTable()
	{
		// Arrange
		var objectIdBefore = await ReadUserSettingsObjectIdAsync();

		// Act
		await ExerciseMigrations.MigrateToAsync(
			Database,
			ExerciseMigrations.RemoveExerciseAttributes,
			TestContext.Current.CancellationToken);

		// Assert
		var objectIdAfter = await ReadUserSettingsObjectIdAsync();

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		objectIdBefore.Should().NotBeNull();
		objectIdAfter.Should().BeNull();
		applied.Should().EndWith(ExerciseMigrations.RemoveExerciseAttributes);
	}

	[Fact]
	public async Task MigrateAsync_AfterRevertingToRemoveExerciseAttributes_RecreatesTheUserSettingsTableEmpty()
	{
		// Arrange
		await InsertAsync(
			"migration-reapplied-owner",
			"lb");

		await ExerciseMigrations.MigrateToAsync(
			Database,
			ExerciseMigrations.RemoveExerciseAttributes,
			TestContext.Current.CancellationToken);

		// Act
		await using (var context = Database.CreateContext())
		{
			await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
		}

		// Assert
		var objectId = await ReadUserSettingsObjectIdAsync();

		var stored = await ReadStoredUnitsAsync();

		var applied = await ExerciseMigrations.ReadAppliedAsync(
			Database,
			TestContext.Current.CancellationToken);

		objectId.Should().NotBeNull();
		stored.Should().BeEmpty();
		applied.Should().EndWith(ExerciseMigrations.AddUserSettings);
	}

	/// <summary>
	///		Inserts one row into dbo.UserSettings with plain SQL, so that only the database's constraints decide whether it is stored.
	/// </summary>
	/// <param name="ownerSubject">
	///		The row's OwnerSubject.
	/// </param>
	/// <param name="weightUnit">
	///		The row's WeightUnit.
	/// </param>
	/// <returns>
	///		A task that completes when the row is inserted.
	/// </returns>
	private async Task InsertAsync(
		string ownerSubject,
		string weightUnit)
	{
		await using var connection = await OpenAsync();

		await using var command = connection.CreateCommand();

		command.CommandText =
			"INSERT INTO dbo.UserSettings (Id, OwnerSubject, WeightUnit, CreatedAt, UpdatedAt) "
			+ "VALUES (NEWID(), @ownerSubject, @weightUnit, SYSDATETIMEOFFSET(), NULL);";

		command.Parameters.Add(
			new SqlParameter(
				"@ownerSubject",
				SqlDbType.NVarChar,
				255)
			{
				Value = ownerSubject
			});

		command.Parameters.Add(
			new SqlParameter(
				"@weightUnit",
				SqlDbType.NVarChar,
				50)
			{
				Value = weightUnit
			});

		await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Reads the owner subject and weight unit of every row of dbo.UserSettings.
	/// </summary>
	/// <returns>
	///		The rows, in owner subject order.
	/// </returns>
	private async Task<IReadOnlyList<(string OwnerSubject, string WeightUnit)>> ReadStoredUnitsAsync()
	{
		await using var connection = await OpenAsync();

		await using var command = connection.CreateCommand();

		command.CommandText = "SELECT OwnerSubject, WeightUnit FROM dbo.UserSettings ORDER BY OwnerSubject;";

		await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

		var rows = new List<(string OwnerSubject, string WeightUnit)>();

		while (await reader.ReadAsync(TestContext.Current.CancellationToken))
		{
			rows.Add(
				(reader.GetString(0),
				reader.GetString(1)));
		}

		return rows;
	}

	/// <summary>
	///		Reads every column of dbo.UserSettings from sys.columns.
	/// </summary>
	/// <returns>
	///		Each column's name, system type, maximum length (in characters for nchar and nvarchar, in bytes otherwise), nullability and collation, in name order.
	/// </returns>
	private async Task<IReadOnlyList<(string Name, string Type, int MaxLength, bool IsNullable, string? Collation)>> ReadColumnsAsync()
	{
		await using var connection = await OpenAsync();

		await using var command = connection.CreateCommand();

		// sys.columns states max_length in bytes; nchar and nvarchar store two bytes per character.
		command.CommandText =
			"SELECT c.name, t.name, "
			+ "CASE WHEN t.name IN (N'nchar', N'nvarchar') AND c.max_length > 0 THEN c.max_length / 2 ELSE c.max_length END, "
			+ "c.is_nullable, c.collation_name "
			+ "FROM sys.columns AS c "
			+ "INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id "
			+ "WHERE c.object_id = OBJECT_ID(N'dbo.UserSettings') "
			+ "ORDER BY c.name;";

		await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

		var columns = new List<(string Name, string Type, int MaxLength, bool IsNullable, string? Collation)>();

		while (await reader.ReadAsync(TestContext.Current.CancellationToken))
		{
			columns.Add(
				(reader.GetString(0),
				reader.GetString(1),
				Convert.ToInt32(reader.GetValue(2)),
				reader.GetBoolean(3),
				reader.IsDBNull(4)
					? null
					: reader.GetString(4)));
		}

		return columns;
	}

	/// <summary>
	///		Reads every index of dbo.UserSettings, its primary key included, from sys.indexes and sys.index_columns.
	/// </summary>
	/// <returns>
	///		Each index's name, whether it is the primary key, whether it is unique, its filter (null when unfiltered) and its key and included columns joined with commas in key order, in name order.
	/// </returns>
	private async Task<IReadOnlyList<(string Name, bool IsPrimaryKey, bool IsUnique, string? Filter, string Columns)>> ReadIndexesAsync()
	{
		await using var connection = await OpenAsync();

		await using var command = connection.CreateCommand();

		command.CommandText =
			"SELECT i.name, i.is_primary_key, i.is_unique, i.filter_definition, c.name "
			+ "FROM sys.indexes AS i "
			+ "INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id "
			+ "INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id "
			+ "WHERE i.object_id = OBJECT_ID(N'dbo.UserSettings') AND i.index_id > 0 "
			+ "ORDER BY i.name, ic.is_included_column, ic.key_ordinal, c.name;";

		await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

		var rows = new List<(string Name, bool IsPrimaryKey, bool IsUnique, string? Filter, string Column)>();

		while (await reader.ReadAsync(TestContext.Current.CancellationToken))
		{
			rows.Add(
				(reader.GetString(0),
				reader.GetBoolean(1),
				reader.GetBoolean(2),
				reader.IsDBNull(3)
					? null
					: reader.GetString(3),
				reader.GetString(4)));
		}

		return
		[
			.. rows
				.GroupBy(row =>
					row.Name)
				.Select(group =>
					(group.Key,
					group.First().IsPrimaryKey,
					group.First().IsUnique,
					group.First().Filter,
					string.Join(
						',',
						group.Select(row =>
							row.Column))))
		];
	}

	/// <summary>
	///		Reads OBJECT_ID(N'dbo.UserSettings'), which is NULL when the table does not exist.
	/// </summary>
	/// <returns>
	///		The object id, or null when there is no such table.
	/// </returns>
	private async Task<int?> ReadUserSettingsObjectIdAsync()
	{
		await using var connection = await OpenAsync();

		await using var command = connection.CreateCommand();

		command.CommandText = "SELECT OBJECT_ID(N'dbo.UserSettings');";

		var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

		return value is null or DBNull
			? null
			: Convert.ToInt32(value);
	}

	/// <summary>
	///		Opens a connection to this test's database.
	/// </summary>
	/// <returns>
	///		The open connection, which the caller disposes.
	/// </returns>
	private async Task<SqlConnection> OpenAsync()
	{
		var connection = new SqlConnection(Database.ConnectionString);

		await connection.OpenAsync(TestContext.Current.CancellationToken);

		return connection;
	}
}
