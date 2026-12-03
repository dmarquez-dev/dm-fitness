using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DMFitness.Infrastructure.Persistence;

/// <summary>
///		Builds <see cref="FitnessDbContext"/> for the "dotnet ef" tools without running the Web host, so no application setting is needed at design time.
///		The connection string comes from the environment variable "ConnectionStrings__FitnessDb" when it is set.
///		Otherwise SQL Server is configured with no connection string, so model-only commands need no database and "database update" takes "--connection".
/// </summary>
internal sealed class FitnessDbContextDesignTimeFactory
	: IDesignTimeDbContextFactory<FitnessDbContext>
{
	private const string ConnectionStringVariable = "ConnectionStrings__FitnessDb";

	/// <summary>
	///		Creates the context for a design-time command.
	/// </summary>
	/// <param name="args">
	///		The arguments passed to the tool after "--"; they are not used.
	/// </param>
	/// <returns>
	///		A context configured for SQL Server.
	/// </returns>
	public FitnessDbContext CreateDbContext(string[] args)
	{
		var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);

		var optionsBuilder = new DbContextOptionsBuilder<FitnessDbContext>();

		if (string.IsNullOrWhiteSpace(connectionString))
		{
			optionsBuilder.UseSqlServer();
		}
		else
		{
			optionsBuilder.UseSqlServer(connectionString);
		}

		return new FitnessDbContext(optionsBuilder.Options);
	}
}
