using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence;

/// <summary>
///		The EF Core database context for the DM Fitness SQL Server database.
///		It maps no entities yet, so it serves only the database health check.
/// </summary>
/// <param name="options">
///		The options that configure the SQL Server provider and connection string.
/// </param>
internal sealed class FitnessDbContext(
	DbContextOptions<FitnessDbContext> options)
		: DbContext(options);
