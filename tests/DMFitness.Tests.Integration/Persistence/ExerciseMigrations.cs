using DMFitness.Tests.Integration.Common.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Names the application's migrations the persistence tests move between, and brings a test database to one of them.
/// </summary>
public static class ExerciseMigrations
{
	/// <summary>
	///		The migration before AddCustomExercises.
	/// </summary>
	public const string AddDataProtectionKeys = "20261218233429_AddDataProtectionKeys";

	/// <summary>
	///		The migration that lets dbo.Exercises hold custom exercises.
	/// </summary>
	public const string AddCustomExercises = "20261223002728_AddCustomExercises";

	/// <summary>
	///		The migration that reduces dbo.Exercises to a name, instructions and two muscle lists.
	/// </summary>
	public const string RemoveExerciseAttributes = "20261223212416_RemoveExerciseAttributes";

	/// <summary>
	///		The migration after <see cref="RemoveExerciseAttributes"/>, which adds dbo.UserSettings and changes no other table.
	/// </summary>
	public const string AddUserSettings = "20261223235130_AddUserSettings";

	/// <summary>
	///		The latest migration, the one a migrate with no target ends at.
	/// </summary>
	public const string Latest = AddUserSettings;

	/// <summary>
	///		Gets the names of the columns dbo.Exercises has after <see cref="RemoveExerciseAttributes"/>, as contract C-3 lists them.
	///		No later migration changes dbo.Exercises, so they are also its columns at <see cref="Latest"/>.
	/// </summary>
	public static IReadOnlyList<string> LatestColumnNames { get; } =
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
	];

	/// <summary>
	///		Applies every migration up to and including the given one by running the SQL script EF Core generates for them, without seeding.
	///		Seeding goes through the current model, which does not write every column an earlier schema requires, so it cannot insert into a database held at an earlier migration.
	/// </summary>
	/// <param name="database">
	///		The empty database to migrate.
	/// </param>
	/// <param name="targetMigration">
	///		The id of the last migration to apply.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		A task that completes when every batch of the script has run.
	/// </returns>
	public static async Task ApplyScriptAsync(
		SqlServerTestDatabase database,
		string targetMigration,
		CancellationToken cancellationToken)
	{
		string script;

		await using (var context = database.CreateContext())
		{
			script = context
				.GetService<IMigrator>()
				.GenerateScript(
					fromMigration: null,
					toMigration: targetMigration);
		}

		await using var connection = new SqlConnection(database.ConnectionString);

		await connection.OpenAsync(cancellationToken);

		foreach (var batch in SplitBatches(script))
		{
			await using var command = connection.CreateCommand();

			command.CommandText = batch;

			await command.ExecuteNonQueryAsync(cancellationToken);
		}
	}

	/// <summary>
	///		Brings an empty database to <see cref="AddCustomExercises"/> holding the whole catalog, without ever applying a later migration.
	///		It applies <see cref="AddDataProtectionKeys"/> by script, inserts every seed record with <see cref="ExerciseTable.InsertCatalogWithRetiredColumnsAsync"/>, and then migrates to <see cref="AddCustomExercises"/> through the application's context, whose seeding finds no catalog row missing.
	///		The script cannot take a database to <see cref="AddCustomExercises"/> itself: running it fails with "Invalid column name 'OwnerSubject'".
	/// </summary>
	/// <param name="database">
	///		The empty database to migrate.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		A task that completes when the database is at <see cref="AddCustomExercises"/>.
	/// </returns>
	public static async Task MigrateToAddCustomExercisesWithCatalogAsync(
		SqlServerTestDatabase database,
		CancellationToken cancellationToken)
	{
		await ApplyScriptAsync(
			database,
			AddDataProtectionKeys,
			cancellationToken);

		await ExerciseTable.InsertCatalogWithRetiredColumnsAsync(
			database.ConnectionString,
			ExerciseSeedFile.Records,
			cancellationToken);

		await MigrateToAsync(
			database,
			AddCustomExercises,
			cancellationToken);
	}

	/// <summary>
	///		Migrates the database up or down to the given migration through the application's context, which seeds the catalog afterwards as every migrate does.
	///		Seeding inserts only the catalog rows that are missing, through the current model; ending at an earlier migration therefore needs a table that already holds the whole catalog, or the insert fails on a column the earlier schema requires.
	/// </summary>
	/// <param name="database">
	///		The database to migrate.
	/// </param>
	/// <param name="targetMigration">
	///		The id of the migration to end at.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		A task that completes when the database is at the migration.
	/// </returns>
	public static async Task MigrateToAsync(
		SqlServerTestDatabase database,
		string targetMigration,
		CancellationToken cancellationToken)
	{
		await using var context = database.CreateContext();

		await context.Database.MigrateAsync(
			targetMigration,
			cancellationToken);
	}

	/// <summary>
	///		Reads the ids of the migrations the database records as applied.
	/// </summary>
	/// <param name="database">
	///		The database to read.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The ids, in the order they were applied.
	/// </returns>
	public static async Task<IReadOnlyList<string>> ReadAppliedAsync(
		SqlServerTestDatabase database,
		CancellationToken cancellationToken)
	{
		await using var context = database.CreateContext();

		return [.. await context.Database.GetAppliedMigrationsAsync(cancellationToken)];
	}

	// The SQL Server script separates its batches with lines holding only "GO", which is a client command, not T-SQL.
	private static IEnumerable<string> SplitBatches(string script)
	{
		var batch = new List<string>();

		foreach (var line in script.Split('\n'))
		{
			var trimmed = line.TrimEnd('\r');

			if (string.Equals(
				trimmed.Trim(),
				"GO",
				StringComparison.OrdinalIgnoreCase))
			{
				if (batch.Exists(batchLine =>
					batchLine.Trim().Length > 0))
				{
					yield return string.Join(
						'\n',
						batch);
				}

				batch.Clear();

				continue;
			}

			batch.Add(trimmed);
		}

		if (batch.Exists(line =>
			line.Trim().Length > 0))
		{
			yield return string.Join(
				'\n',
				batch);
		}
	}
}
