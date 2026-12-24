using System.Data;
using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		Reads dbo.UserSettings with plain SQL, an instrument independent of the application's EF Core model and repository.
/// </summary>
public static class UserSettingsTable
{
	/// <summary>
	///		Reads every row whose OwnerSubject is exactly <paramref name="ownerSubject"/>.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <param name="ownerSubject">
	///		The owner's DM Auth "sub".
	/// </param>
	/// <returns>
	///		The rows, in Id order.
	/// </returns>
	public static async Task<IReadOnlyList<StoredUserSettings>> ReadOwnedAsync(
		string connectionString,
		string ownerSubject)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(TestContext.Current.CancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText = "SELECT Id, WeightUnit, UpdatedAt FROM dbo.UserSettings WHERE OwnerSubject = @ownerSubject ORDER BY Id;";

		command.Parameters.Add(
			new SqlParameter(
				"@ownerSubject",
				SqlDbType.NVarChar,
				255)
			{
				Value = ownerSubject
			});

		await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

		var rows = new List<StoredUserSettings>();

		while (await reader.ReadAsync(TestContext.Current.CancellationToken))
		{
			rows.Add(
				new StoredUserSettings(
					reader.GetGuid(0),
					reader.GetString(1),
					reader.IsDBNull(2)
						? null
						: reader.GetDateTimeOffset(2)));
		}

		return rows;
	}

	/// <summary>
	///		Counts every row of dbo.UserSettings, whoever owns it.
	/// </summary>
	/// <param name="connectionString">
	///		A connection string to the database.
	/// </param>
	/// <returns>
	///		The number of rows.
	/// </returns>
	public static async Task<int> CountAsync(string connectionString)
	{
		await using var connection = new SqlConnection(connectionString);

		await connection.OpenAsync(TestContext.Current.CancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText = "SELECT COUNT(*) FROM dbo.UserSettings;";

		return Convert.ToInt32(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
	}
}
