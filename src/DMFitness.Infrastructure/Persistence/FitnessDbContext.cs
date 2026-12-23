using DMFitness.Domain.Entities.Exercise;
using DMFitness.Domain.Entities.UserSettings;
using DMFitness.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DMFitness.Infrastructure.Persistence;

/// <summary>
///		The EF Core database context for the DM Fitness SQL Server database.
///		It maps the exercise catalog and seeds it from the embedded free-exercise-db file after every migrate, create or "dotnet ef database update".
///		It also stores each user's settings and the API's Data Protection keys.
/// </summary>
/// <param name="options">
///		The options that configure the SQL Server provider and connection string.
/// </param>
internal sealed class FitnessDbContext(
	DbContextOptions<FitnessDbContext> options)
		: DbContext(options), IDataProtectionKeyContext
{
	/// <summary>
	///		Gets the exercises of the shared catalog.
	/// </summary>
	public DbSet<Exercise> Exercises =>
		Set<Exercise>();

	/// <summary>
	///		Gets the settings each user has saved, at most one per user.
	/// </summary>
	public DbSet<UserSettings> UserSettings =>
		Set<UserSettings>();

	/// <summary>
	///		Gets the Data Protection keys, which encrypt the session cookie and the sign-in state.
	/// </summary>
	public DbSet<DataProtectionKey> DataProtectionKeys =>
		Set<DataProtectionKey>();

	/// <summary>
	///		Configures seeding on the context itself, so every way the context is built seeds the catalog.
	///		Both delegates run the same logic, because EF Core tools and migration bundles call only the synchronous one.
	/// </summary>
	/// <param name="optionsBuilder">
	///		The builder for this context's options.
	/// </param>
	protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
	{
		optionsBuilder
			.UseSeeding((context, _) =>
				ExerciseSeeder.Seed(context))
			.UseAsyncSeeding((context, _, cancellationToken) =>
				ExerciseSeeder.SeedAsync(
					context,
					cancellationToken));
	}

	/// <summary>
	///		Applies every entity configuration declared in this assembly.
	/// </summary>
	/// <param name="modelBuilder">
	///		The builder for this context's model.
	/// </param>
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(FitnessDbContext).Assembly);
	}
}
