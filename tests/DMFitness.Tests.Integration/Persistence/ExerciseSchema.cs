using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Persistence;

/// <summary>
///		Reads the shape of dbo.Exercises from the SQL Server catalog views, an instrument independent of EF Core's model.
/// </summary>
public static class ExerciseSchema
{
	/// <summary>
	///		Reads every column of dbo.Exercises.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The columns, in name order.
	/// </returns>
	public static async Task<IReadOnlyList<ExerciseColumn>> ReadColumnsAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		// sys.columns states max_length in bytes; nchar and nvarchar store two bytes per character.
		command.CommandText =
			"SELECT c.name, t.name, "
			+ "CASE WHEN t.name IN (N'nchar', N'nvarchar') AND c.max_length > 0 THEN c.max_length / 2 ELSE c.max_length END, "
			+ "c.is_nullable, c.collation_name "
			+ "FROM sys.columns AS c "
			+ "INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id "
			+ "WHERE c.object_id = OBJECT_ID(N'dbo.Exercises') "
			+ "ORDER BY c.name;";

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var columns = new List<ExerciseColumn>();

		while (await reader.ReadAsync(cancellationToken))
		{
			columns.Add(
				new ExerciseColumn(
					reader.GetString(0),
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
	///		Reads every index of dbo.Exercises, its primary key included.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The indexes, in name order.
	/// </returns>
	public static async Task<IReadOnlyList<ExerciseIndex>> ReadIndexesAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText =
			"SELECT i.name, i.is_unique, i.filter_definition, ic.is_included_column, c.name "
			+ "FROM sys.indexes AS i "
			+ "INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id "
			+ "INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id "
			+ "WHERE i.object_id = OBJECT_ID(N'dbo.Exercises') AND i.index_id > 0 "
			+ "ORDER BY i.name, ic.is_included_column, ic.key_ordinal, c.name;";

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var rows = new List<(string Index, bool IsUnique, string? Filter, bool IsIncluded, string Column)>();

		while (await reader.ReadAsync(cancellationToken))
		{
			rows.Add(
				(reader.GetString(0),
				reader.GetBoolean(1),
				reader.IsDBNull(2)
					? null
					: reader.GetString(2),
				reader.GetBoolean(3),
				reader.GetString(4)));
		}

		return
		[
			.. rows
				.GroupBy(row =>
					row.Index)
				.Select(group =>
					new ExerciseIndex(
						group.Key,
						group.First().IsUnique,
						group.First().Filter,
						[
							.. group
								.Where(row =>
									!row.IsIncluded)
								.Select(row =>
									row.Column)
						],
						[
							.. group
								.Where(row =>
									row.IsIncluded)
								.Select(row =>
									row.Column)
						]))
		];
	}

	/// <summary>
	///		Reads every default constraint whose parent is dbo.Exercises.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		Each constraint as "constraint name on column name", in that order.
	/// </returns>
	public static async Task<IReadOnlyList<string>> ReadDefaultConstraintsAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText =
			"SELECT dc.name + N' on ' + c.name "
			+ "FROM sys.default_constraints AS dc "
			+ "INNER JOIN sys.columns AS c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id "
			+ "WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Exercises') "
			+ "ORDER BY dc.name;";

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var constraints = new List<string>();

		while (await reader.ReadAsync(cancellationToken))
		{
			constraints.Add(reader.GetString(0));
		}

		return constraints;
	}

	/// <summary>
	///		Reads the database's default collation, which a column created without a collation takes.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The collation's name.
	/// </returns>
	public static async Task<string> ReadDatabaseCollationAsync(
		string connectionString,
		CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText = "SELECT CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation'));";

		return (string)(await command.ExecuteScalarAsync(cancellationToken)
			?? throw new InvalidOperationException("The database reported no collation."));
	}
}
