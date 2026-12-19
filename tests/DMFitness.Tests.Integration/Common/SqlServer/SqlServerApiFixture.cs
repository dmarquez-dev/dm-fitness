using Microsoft.EntityFrameworkCore;

namespace DMFitness.Tests.Integration.Common.SqlServer;

/// <summary>
///		A class fixture that gives one test class its own database, migrated and seeded by the application's migration, and a host that reads it.
///		The database is dropped when the fixture is disposed. Apart from the Data Protection keys the host stores, tests that use it only read, so they may share it within the class.
/// </summary>
public sealed class SqlServerApiFixture
	: IAsyncLifetime
{
	private SqlServerTestDatabase? _database;

	private SqlServerApiFactory? _factory;

	/// <summary>
	///		Gets the class's database.
	/// </summary>
	public SqlServerTestDatabase Database =>
		_database ?? throw new InvalidOperationException("The test database was not created.");

	/// <summary>
	///		Gets the host that reads the class's database.
	/// </summary>
	public SqlServerApiFactory Factory =>
		_factory ?? throw new InvalidOperationException("The test host was not created.");

	/// <summary>
	///		Creates the database, migrates it (which seeds the catalog) and creates the host.
	///		A database created before a failure is dropped before the failure propagates.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is migrated.
	/// </returns>
	public async ValueTask InitializeAsync()
	{
		var database = await SqlServerTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

		try
		{
			await using (var context = database.CreateContext())
			{
				await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
			}

			_factory = new SqlServerApiFactory(database.ConnectionString);
			_database = database;
		}
		catch
		{
			await database.DisposeAsync();

			throw;
		}
	}

	/// <summary>
	///		Disposes the host, then drops the database.
	/// </summary>
	/// <returns>
	///		A task that completes when the database is gone.
	/// </returns>
	public async ValueTask DisposeAsync()
	{
		if (_factory is not null)
		{
			await _factory.DisposeAsync();
		}

		if (_database is not null)
		{
			await _database.DisposeAsync();
		}
	}
}
