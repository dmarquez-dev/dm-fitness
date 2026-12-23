using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Reads and changes dbo.Exercises with plain SQL, an instrument independent of EF Core and of the application's repository.
/// </summary>
public static class ExerciseTable
{
	// A fixed creation time for the rows this class inserts, so none depends on the wall clock.
	private static readonly DateTimeOffset FixedCreatedAt = new(
		2026,
		1,
		1,
		0,
		0,
		0,
		TimeSpan.Zero);

	/// <summary>
	///		Reads every row of dbo.Exercises, ordered by Name and then Id.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The rows, in "ORDER BY Name, Id" order.
	/// </returns>
	public static async Task<IReadOnlyList<ExerciseRow>> ReadAllAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText =
			"SELECT Id, CreatedAt, SourceId, Name, Force, Level, Mechanic, Equipment, PrimaryMuscles, SecondaryMuscles, Instructions, Category "
			+ "FROM dbo.Exercises ORDER BY Name, Id;";

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var rows = new List<ExerciseRow>();

		while (await reader.ReadAsync(cancellationToken))
		{
			rows.Add(
				new ExerciseRow(
					reader.GetGuid(0),
					reader.GetFieldValue<DateTimeOffset>(1),
					new ExerciseFields(
						reader.GetString(2),
						reader.GetString(3),
						NullableString(
							reader,
							4),
						reader.GetString(5),
						NullableString(
							reader,
							6),
						NullableString(
							reader,
							7),
						JsonStrings(reader.GetString(8)),
						JsonStrings(reader.GetString(9)),
						JsonStrings(reader.GetString(10)),
						reader.GetString(11))));
		}

		return rows;
	}

	/// <summary>
	///		Deletes the row with the given SourceId.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="sourceId">
	///		The SourceId of the row to delete.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The number of rows deleted.
	/// </returns>
	public static async Task<int> DeleteBySourceIdAsync(
		string connectionString,
		string sourceId,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText = "DELETE FROM dbo.Exercises WHERE SourceId = @sourceId;";
		command.Parameters.AddWithValue(
			"@sourceId",
			sourceId);

		return await command.ExecuteNonQueryAsync(cancellationToken);
	}

	/// <summary>
	///		Reads every column of every row of dbo.Exercises, catalog and custom rows alike.
	///		The table must have the columns the migration AddCustomExercises adds.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The rows, in "ORDER BY Id" order.
	/// </returns>
	public static async Task<IReadOnlyList<StoredExercise>> ReadStoredAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText =
			"SELECT Id, CreatedAt, UpdatedAt, OwnerSubject, SourceId, Name, Force, Level, Mechanic, Equipment, PrimaryMuscles, SecondaryMuscles, Instructions, Category "
			+ "FROM dbo.Exercises ORDER BY Id;";

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var rows = new List<StoredExercise>();

		while (await reader.ReadAsync(cancellationToken))
		{
			rows.Add(
				new StoredExercise(
					reader.GetGuid(0),
					reader.GetFieldValue<DateTimeOffset>(1),
					reader.IsDBNull(2)
						? null
						: reader.GetFieldValue<DateTimeOffset>(2),
					NullableString(
						reader,
						3),
					NullableString(
						reader,
						4),
					reader.GetString(5),
					NullableString(
						reader,
						6),
					reader.GetString(7),
					NullableString(
						reader,
						8),
					NullableString(
						reader,
						9),
					reader.GetString(10),
					reader.GetString(11),
					reader.GetString(12),
					reader.GetString(13)));
		}

		return rows;
	}

	/// <summary>
	///		Inserts one row with the given SourceId, owner and name, and fixed values in every other column.
	///		The table must have the columns the migration AddCustomExercises adds.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="sourceId">
	///		The row's SourceId, or null.
	/// </param>
	/// <param name="ownerSubject">
	///		The row's OwnerSubject, or null.
	/// </param>
	/// <param name="name">
	///		The row's name.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The new row's Id.
	/// </returns>
	/// <exception cref="SqlException">
	///		Thrown when SQL Server refuses the row, for example with error 2601 when it duplicates a unique index's key.
	/// </exception>
	public static async Task<Guid> InsertAsync(
		string connectionString,
		string? sourceId,
		string? ownerSubject,
		string name,
		CancellationToken cancellationToken)
	{
		var id = Guid.NewGuid();

		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText =
			"INSERT INTO dbo.Exercises (Id, SourceId, OwnerSubject, Name, Force, Level, Mechanic, Equipment, PrimaryMuscles, SecondaryMuscles, Instructions, Category, CreatedAt, UpdatedAt) "
			+ "VALUES (@id, @sourceId, @ownerSubject, @name, NULL, N'beginner', NULL, NULL, N'[]', N'[]', N'[]', N'strength', @createdAt, NULL);";

		command.Parameters.AddWithValue(
			"@id",
			id);

		command.Parameters.AddWithValue(
			"@sourceId",
			(object?)sourceId ?? DBNull.Value);

		command.Parameters.AddWithValue(
			"@ownerSubject",
			(object?)ownerSubject ?? DBNull.Value);

		command.Parameters.AddWithValue(
			"@name",
			name);

		command.Parameters.AddWithValue(
			"@createdAt",
			FixedCreatedAt);

		await command.ExecuteNonQueryAsync(cancellationToken);

		return id;
	}

	/// <summary>
	///		Inserts one catalog row per record, in one transaction, writing only the columns dbo.Exercises had before the migration AddCustomExercises.
	///		It works on the schema of 20261218233429_AddDataProtectionKeys and on every later one.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="records">
	///		The records to insert.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		A task that completes when every row is committed.
	/// </returns>
	public static async Task InsertCatalogAsync(
		string connectionString,
		IReadOnlyList<ExerciseFields> records,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

		foreach (var record in records)
		{
			await using var command = connection.CreateCommand();

			command.Transaction = transaction;
			command.CommandText =
				"INSERT INTO dbo.Exercises (Id, SourceId, Name, Force, Level, Mechanic, Equipment, PrimaryMuscles, SecondaryMuscles, Instructions, Category, CreatedAt) "
				+ "VALUES (@id, @sourceId, @name, @force, @level, @mechanic, @equipment, @primaryMuscles, @secondaryMuscles, @instructions, @category, @createdAt);";

			command.Parameters.AddWithValue(
				"@id",
				Guid.NewGuid());

			command.Parameters.AddWithValue(
				"@sourceId",
				record.SourceId);

			command.Parameters.AddWithValue(
				"@name",
				record.Name);

			command.Parameters.AddWithValue(
				"@force",
				(object?)record.Force ?? DBNull.Value);

			command.Parameters.AddWithValue(
				"@level",
				record.Level);

			command.Parameters.AddWithValue(
				"@mechanic",
				(object?)record.Mechanic ?? DBNull.Value);

			command.Parameters.AddWithValue(
				"@equipment",
				(object?)record.Equipment ?? DBNull.Value);

			command.Parameters.AddWithValue(
				"@primaryMuscles",
				JsonSerializer.Serialize(record.PrimaryMuscles));

			command.Parameters.AddWithValue(
				"@secondaryMuscles",
				JsonSerializer.Serialize(record.SecondaryMuscles));

			command.Parameters.AddWithValue(
				"@instructions",
				JsonSerializer.Serialize(record.Instructions));

			command.Parameters.AddWithValue(
				"@category",
				record.Category);

			command.Parameters.AddWithValue(
				"@createdAt",
				FixedCreatedAt);

			await command.ExecuteNonQueryAsync(cancellationToken);
		}

		await transaction.CommitAsync(cancellationToken);
	}

	private static string? NullableString(
		SqlDataReader reader,
		int ordinal) =>
			reader.IsDBNull(ordinal)
				? null
				: reader.GetString(ordinal);

	private static IReadOnlyList<string> JsonStrings(string json) =>
		JsonSerializer.Deserialize<List<string>>(json)
			?? throw new InvalidOperationException($"The column value '{json}' is not a JSON array of strings.");
}
