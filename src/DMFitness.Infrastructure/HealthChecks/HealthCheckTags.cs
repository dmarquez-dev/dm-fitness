namespace DMFitness.Infrastructure.HealthChecks;

/// <summary>
///		The tags that assign a registered health check to a <see cref="DMFitness.Application.Features.Health.DTOs.HealthScope"/>.
/// </summary>
internal static class HealthCheckTags
{
	/// <summary>
	///		Marks a check that needs no external dependency.
	///		Live checks run for both the Live and the Ready scope.
	/// </summary>
	public const string Live = "live";

	/// <summary>
	///		Marks a check of an external dependency, such as the database.
	///		Ready checks run for the Ready scope only.
	/// </summary>
	public const string Ready = "ready";
}
