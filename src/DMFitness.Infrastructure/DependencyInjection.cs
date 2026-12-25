using DMFitness.Application.Common.Interfaces;
using DMFitness.Infrastructure.HealthChecks;
using DMFitness.Infrastructure.Persistence;
using DMFitness.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DMFitness.Infrastructure;

/// <summary>
///		Registers the Infrastructure layer's services.
/// </summary>
public static class DependencyInjection
{
	private const string ConnectionStringName = "FitnessDb";

	private const string ConnectionStringKey = "ConnectionStrings:" + ConnectionStringName;

	private const string DatabaseCheckName = "database";

	// Changing this name makes every existing session cookie unreadable.
	private const string DataProtectionApplicationName = "DMFitness";

	private static readonly TimeSpan DatabaseCheckTimeout = TimeSpan.FromSeconds(5);

	/// <summary>
	///		Registers the SQL Server database context, the exercise read and write repositories, the user settings repository, the health-check service with its database check, and the health-check runner.
	///		Data Protection keys are stored in the same database under a fixed application name, so every API host on that database reads the same session cookies.
	///		The connection string is read from "ConnectionStrings:FitnessDb" and validated here, so a missing value fails startup.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <param name="configuration">
	///		The application configuration that holds the connection string.
	/// </param>
	/// <returns>
	///		The service collection, for chaining.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="services"/> or <paramref name="configuration"/> is null.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	///		Thrown when "ConnectionStrings:FitnessDb" is missing, empty or whitespace.
	/// </exception>
	public static IServiceCollection AddInfrastructure(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		var connectionString = configuration.GetConnectionString(ConnectionStringName);

		if (string.IsNullOrWhiteSpace(connectionString))
		{
			throw new InvalidOperationException(
				$"The configuration value '{ConnectionStringKey}' is missing or empty.");
		}

		services.AddDbContext<FitnessDbContext>(
			options =>
				options.UseSqlServer(connectionString),
			contextLifetime: ServiceLifetime.Scoped,
			optionsLifetime: ServiceLifetime.Scoped);

		services
			.AddDataProtection()
			.SetApplicationName(DataProtectionApplicationName)
			.PersistKeysToDbContext<FitnessDbContext>();

		services
			.AddHealthChecks()
			.AddDbContextCheck<FitnessDbContext>(
				name: DatabaseCheckName,
				failureStatus: HealthStatus.Unhealthy,
				tags: [HealthCheckTags.Ready]);

		// AddDbContextCheck takes no timeout, so the database registration's timeout is set here.
		services.Configure<HealthCheckServiceOptions>(options =>
		{
			foreach (var registration in options.Registrations)
			{
				if (registration.Name == DatabaseCheckName)
				{
					registration.Timeout = DatabaseCheckTimeout;
				}
			}
		});

		services.AddScoped<IExerciseReadRepository, ExerciseReadRepository>();
		services.AddScoped<IExerciseRepository, ExerciseRepository>();
		services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();

		services.AddSingleton<IHealthCheckRunner, HealthCheckRunner>();

		return services;
	}
}
