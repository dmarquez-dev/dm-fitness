// frozen: 20261120-0335-foundation, Gate 2
//
// Infrastructure surface shared by T2 (declares and implements) and T3 (calls it from Program.cs and
// configures it from integration tests). Declarations only.
//
// Source-tree homes (T2-owned):
//   src/DMFitness.Infrastructure/DependencyInjection.cs          AddInfrastructure
//   src/DMFitness.Infrastructure/Persistence/FitnessDbContext.cs FitnessDbContext (T2-internal; no other task
//     references it this session, so it is described here, not declared)
//
// Configuration read by AddInfrastructure:
//   "ConnectionStrings:FitnessDb" (string). Required.
//
// What AddInfrastructure registers:
//   - FitnessDbContext (scoped), SQL Server provider, connection string "ConnectionStrings:FitnessDb".
//     The context declares no DbSet and configures no entity: there are no tables this session.
//   - The health-check service, with exactly one check this session:
//       name "database", tagged for HealthScope.Ready only, failure status Unhealthy, bounded by a
//       timeout of at most 5 seconds.
//   - IHealthCheckRunner (from application-health.cs), implemented over that health-check service:
//       HealthScope.Live  -> runs only Live-tagged checks (none this session, so returns an empty list);
//       HealthScope.Ready -> runs Live-tagged and Ready-tagged checks (so returns the "database" entry).
//     Each entry's Name is the check's registered name; Status maps Healthy/Degraded/Unhealthy 1:1.
//
// Error cases:
//   - "ConnectionStrings:FitnessDb" missing, empty or whitespace -> AddInfrastructure throws
//     InvalidOperationException whose message names "ConnectionStrings:FitnessDb", at registration
//     time (so the host fails at startup, not on the first request). The value is never echoed.
//   - null services or configuration -> ArgumentNullException.
//   - Database unreachable -> not an exception: the "database" entry reports HealthState.Unhealthy.
//
// Ordering guarantees: RunAsync returns entries ordered by check name, ordinal.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Infrastructure
{
	public static class DependencyInjection
	{
		public static extern IServiceCollection AddInfrastructure(
			this IServiceCollection services,
			IConfiguration configuration);
	}
}
