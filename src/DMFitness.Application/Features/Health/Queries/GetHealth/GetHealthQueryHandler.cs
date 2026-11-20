using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Health.DTOs;

namespace DMFitness.Application.Features.Health.Queries.GetHealth;

/// <summary>
///		Handles the <see cref="GetHealthQuery"/> by running the scope's health checks and reporting the worst status among them.
/// </summary>
/// <param name="healthCheckRunner">
///		The runner that executes the scope's health checks.
/// </param>
public sealed class GetHealthQueryHandler(
	IHealthCheckRunner healthCheckRunner)
		: IQueryHandler<GetHealthQuery, HealthDto>
{
	/// <summary>
	///		Handles the <see cref="GetHealthQuery"/> by returning the scope's checks and their worst status.
	///		The status is <see cref="HealthState.Healthy"/> when the scope has no checks.
	/// </summary>
	/// <param name="query">
	///		The query naming the scope to check.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<HealthDto> HandleAsync(
		GetHealthQuery query,
		CancellationToken cancellationToken)
	{
		var checks = await healthCheckRunner.RunAsync(
			query.Scope,
			cancellationToken);

		var status = HealthState.Healthy;

		foreach (var check in checks)
		{
			if (check.Status == HealthState.Unhealthy)
			{
				status = HealthState.Unhealthy;
			}
			else if (check.Status == HealthState.Degraded && status == HealthState.Healthy)
			{
				status = HealthState.Degraded;
			}
		}

		return new HealthDto(
			status,
			checks);
	}
}
