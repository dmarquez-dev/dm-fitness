using Microsoft.AspNetCore.Hosting;

namespace DMFitness.Tests.Integration.Common.SqlServer;

/// <summary>
///		Hosts the Web API in memory exactly as <see cref="DMFitnessApiFactory"/> does, except that its database is a reachable test database.
///		Its Data Protection keys therefore go where the application's own registration puts them, in that database.
/// </summary>
/// <param name="connectionString">
///		A connection string to the test database the host reads.
/// </param>
public sealed class SqlServerApiFactory(
	string connectionString)
		: DMFitnessApiFactory
{
	/// <inheritdoc />
	protected override bool KeepsDataProtectionKeysInMemory =>
		false;

	/// <summary>
	///		Applies the base configuration, then points "ConnectionStrings:FitnessDb" at the test database.
	/// </summary>
	/// <param name="builder">
	///		The web host builder to configure.
	/// </param>
	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		base.ConfigureWebHost(builder);

		builder.UseSetting(
			"ConnectionStrings:FitnessDb",
			connectionString);
	}
}
