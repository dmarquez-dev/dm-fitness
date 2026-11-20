using DMFitness.Application.Features.Health.DTOs;

namespace DMFitness.Application.Features.Health.Queries.GetHealth;

/// <summary>
///		The health of the application for one scope.
/// </summary>
/// <param name="Status">
///		The worst status among <paramref name="Checks"/>, or <see cref="HealthState.Healthy"/> when there are none.
/// </param>
/// <param name="Checks">
///		The result of every check in the scope, in the order the runner returned them.
///		It is non-null and possibly empty.
/// </param>
public record HealthDto(
	HealthState Status,
	IReadOnlyList<HealthCheckDto> Checks);
