using Microsoft.Data.SqlClient;

namespace DMFitness.Tests.Integration.Common.SqlServer;

/// <summary>
///		Names the SQL Server the database-backed integration tests run against.
///		The connection string comes from <see cref="EnvironmentVariableName"/> and falls back to <see cref="DefaultConnectionString"/>; it carries no database.
/// </summary>
public static class SqlServerTestServer
{
	/// <summary>
	///		The environment variable that holds the test server's connection string, without a Database or Initial Catalog keyword.
	/// </summary>
	public const string EnvironmentVariableName = "DMFITNESS_TEST_SQLSERVER";

	/// <summary>
	///		The connection string used when <see cref="EnvironmentVariableName"/> is unset or empty: the local named instance the README requires.
	/// </summary>
	public const string DefaultConnectionString =
		@"Server=localhost\Dev;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5";

	/// <summary>
	///		Gets the connection string of the test server, read from <see cref="EnvironmentVariableName"/> on every call.
	/// </summary>
	public static string ConnectionString
	{
		get
		{
			var configured = Environment.GetEnvironmentVariable(EnvironmentVariableName);

			return string.IsNullOrWhiteSpace(configured)
				? DefaultConnectionString
				: configured;
		}
	}

	/// <summary>
	///		Returns the server a connection string names, for failure messages.
	/// </summary>
	/// <param name="connectionString">
	///		The connection string to describe.
	/// </param>
	/// <returns>
	///		The data source, or a note that the connection string could not be parsed.
	/// </returns>
	public static string DescribeServer(string connectionString)
	{
		try
		{
			return new SqlConnectionStringBuilder(connectionString).DataSource;
		}
		catch (Exception exception) when (exception is ArgumentException or FormatException or KeyNotFoundException)
		{
			return $"(unparseable connection string: {exception.Message})";
		}
	}
}
