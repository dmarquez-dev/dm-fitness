using DMFitness.Application.Features.Health.DTOs;

namespace DMFitness.Application.Common.Interfaces;

/// <summary>
///		Runs the health checks that belong to a scope.
/// </summary>
public interface IHealthCheckRunner
{
	/// <summary>
	///		Runs every health check in the given scope and returns their results.
	///		It never returns null, and returns an empty list when the scope has no checks.
	/// </summary>
	/// <param name="scope">
	///		The scope whose checks are run.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	Task<IReadOnlyList<HealthCheckDto>> RunAsync(
		HealthScope scope,
		CancellationToken cancellationToken);
}
