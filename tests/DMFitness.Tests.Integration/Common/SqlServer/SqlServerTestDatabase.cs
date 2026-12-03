using DMFitness.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Common.SqlServer;

/// <summary>
///		An empty database on the test server, named "DMFitness_Test_" followed by 32 lowercase hex digits, which is dropped on disposal.
///		Creating it fails with a message naming <see cref="SqlServerTestServer.EnvironmentVariableName"/> and the server, so a missing server fails the test instead of skipping it.
/// </summary>
public sealed class SqlServerTestDatabase
	: IAsyncDisposable
{
	/// <summary>
	///		The prefix of every database this class creates; nothing else is ever created or dropped.
	/// </summary>
	public const string NamePrefix = "DMFitness_Test_";

	private readonly string _serverConnectionString;

	private SqlServerTestDatabase(
		string serverConnectionString,
		string name)
	{
		_serverConnectionString = serverConnectionString;
		Name = name;

		ConnectionString = new SqlConnectionStringBuilder(serverConnectionString)
		{
			InitialCatalog = name
		}.ConnectionString;
	}

	/// <summary>
	///		Gets the database's name.
	/// </summary>
	public string Name { get; }

	/// <summary>
	///		Gets a connection string to the database.
	/// </summary>
	public string ConnectionString { get; }

	/// <summary>
	///		Creates a new, empty database on the server <see cref="SqlServerTestServer.ConnectionString"/> names.
	/// </summary>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <returns>
	///		The database, which the caller disposes to drop it.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the server cannot be reached or the database cannot be created; the message names the environment variable and the server.
	/// </exception>
	public static async Task<SqlServerTestDatabase> CreateAsync(CancellationToken cancellationToken)
	{
		var serverConnectionString = SqlServerTestServer.ConnectionString;
		var name = NamePrefix + Guid.NewGuid().ToString("N");

		try
		{
			var database = new SqlServerTestDatabase(
				serverConnectionString,
				name);

			await database.ExecuteOnMasterAsync(
				$"CREATE DATABASE [{name}];",
				cancellationToken);

			return database;
		}
		catch (Exception exception) when (exception is SqlException or ArgumentException or InvalidOperationException or KeyNotFoundException or FormatException)
		{
			throw new InvalidOperationException(
				$"Could not create the test database '{name}' on SQL Server '{SqlServerTestServer.DescribeServer(serverConnectionString)}'. "
				+ $"Set {SqlServerTestServer.EnvironmentVariableName} to the connection string of a reachable SQL Server, without a database, "
				+ $"or make the default server reachable ({SqlServerTestServer.DefaultConnectionString}). {exception.Message}",
				exception);
		}
	}

	/// <summary>
	///		Creates a context on this database, configured as the application configures it, so migrating it runs the application's migration and seeding.
	/// </summary>
	/// <returns>
	///		The context, which the caller disposes.
	/// </returns>
	internal FitnessDbContext CreateContext()
	{
		var options = new DbContextOptionsBuilder<FitnessDbContext>()
			.UseSqlServer(ConnectionString)
			.Options;

		return new FitnessDbContext(options);
	}

	/// <summary>
	///		Drops the database, closing any connection still open to it.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is gone.
	/// </returns>
	public async ValueTask DisposeAsync()
	{
		using (var pooled = new SqlConnection(ConnectionString))
		{
			SqlConnection.ClearPool(pooled);
		}

		await ExecuteOnMasterAsync(
			$"IF DB_ID(N'{Name}') IS NOT NULL BEGIN ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}]; END;",
			CancellationToken.None);
	}

	private async Task ExecuteOnMasterAsync(
		string commandText,
		CancellationToken cancellationToken)
	{
		var masterConnectionString = new SqlConnectionStringBuilder(_serverConnectionString)
		{
			InitialCatalog = "master"
		}.ConnectionString;

		await using var connection = new SqlConnection(masterConnectionString);

		await connection.OpenAsync(cancellationToken);

		await using var command = connection.CreateCommand();

		command.CommandText = commandText;

		await command.ExecuteNonQueryAsync(cancellationToken);
	}
}
