using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Reads and changes dbo.Exercises with plain SQL, an instrument independent of EF Core and of the application's repository.
/// </summary>
public static class ExerciseTable
{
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
