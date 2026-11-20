using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Health.DTOs;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DMFitness.Infrastructure.HealthChecks;

/// <summary>
///		Runs the registered health checks that belong to a scope, through the built-in health-check service.
/// </summary>
/// <param name="healthCheckService">
///		The built-in service that runs the registered health checks.
/// </param>
internal sealed class HealthCheckRunner(
	HealthCheckService healthCheckService)
		: IHealthCheckRunner
{
	/// <summary>
	///		Runs every health check in the given scope and returns their results ordered by check name, ordinal.
	/// </summary>
	/// <param name="scope">
	///		The scope whose checks are run.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<IReadOnlyList<HealthCheckDto>> RunAsync(
		HealthScope scope,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var predicate = PredicateFor(scope);

		var report = await healthCheckService.CheckHealthAsync(
			predicate,
			cancellationToken);

		return report.Entries
			.OrderBy(
				entry =>
					entry.Key,
				StringComparer.Ordinal)
			.Select(entry =>
				new HealthCheckDto(
					entry.Key,
					ToHealthState(entry.Value.Status)))
			.ToList();
	}

	/// <summary>
	///		Selects the checks a scope runs: Live runs Live-tagged checks; Ready runs Live- and Ready-tagged checks.
	/// </summary>
	/// <param name="scope">
	///		The scope to select checks for.
	/// </param>
	private static Func<HealthCheckRegistration, bool> PredicateFor(HealthScope scope) =>
		scope switch
		{
			HealthScope.Live => registration =>
				registration.Tags.Contains(HealthCheckTags.Live),
			HealthScope.Ready => registration =>
				registration.Tags.Contains(HealthCheckTags.Live)
					|| registration.Tags.Contains(HealthCheckTags.Ready),
			_ => throw new ArgumentOutOfRangeException(
				nameof(scope),
				scope,
				"The health scope is not recognised.")
		};

	/// <summary>
	///		Maps a built-in health status to the Application's health state, one to one.
	/// </summary>
	/// <param name="status">
	///		The status a health check reported.
	/// </param>
	private static HealthState ToHealthState(HealthStatus status) =>
		status switch
		{
			HealthStatus.Healthy => HealthState.Healthy,
			HealthStatus.Degraded => HealthState.Degraded,
			HealthStatus.Unhealthy => HealthState.Unhealthy,
			_ => throw new ArgumentOutOfRangeException(
				nameof(status),
				status,
				"The health status is not recognised.")
		};
}
