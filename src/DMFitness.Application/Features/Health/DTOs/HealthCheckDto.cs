namespace DMFitness.Application.Features.Health.DTOs;

/// <summary>
///		The result of one health check.
/// </summary>
/// <param name="Name">
///		The name of the check.
///		It is non-null and non-empty.
/// </param>
/// <param name="Status">
///		The status the check reported.
/// </param>
public record HealthCheckDto(
	string Name,
	HealthState Status);
